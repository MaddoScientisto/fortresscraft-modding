using System;
using UnityEngine;

public sealed class ModHopperProjector : MachineEntity
{
    private const float ProjectionSize = 0.72f;
    private const float ProjectionLift = 0.04f;
    private const float BeamBaseOffset = -0.75f;
    private const float BeamHeight = 0.25f;
    private const float BeamBottomRadius = 0.06f;
    private const float BeamTopRadius = 0.18f;
    private const string AmountLabelName = "MaddoScientisto.HopperProjectorCount";
    private const float AmountCharacterSize = 0.04f;
    private const float AmountOutlineOffset = 0.0035f;
    private static readonly Vector2[] AmountOutlineOffsets =
    {
        new Vector2(-1f, 0f),
        new Vector2(1f, 0f),
        new Vector2(0f, -1f),
        new Vector2(0f, 1f)
    };

    private GameObject mAnchor;
    private GameObject mBeam;
    private Mesh mBeamMesh;
    private MeshRenderer mBeamRenderer;
    private GameObject mProjection;
    private Mesh mProjectionMesh;
    private MeshRenderer mProjectionRenderer;
    private GameObject mAmountLabelRoot;
    private TextMesh mAmountText;
    private TextMesh[] mAmountOutlineTexts;
    private string mRenderedIcon;
    private string mLastVisualError;
    private string mLastProjectionState;
    private int mRenderedAmountCount = int.MinValue;
    private readonly object mPendingProjectionRefreshLock = new object();
    private ProjectionRefreshData mPendingProjectionRefresh;
    private bool mHasPendingProjectionRefresh;
    private volatile bool mDeleted;
    private volatile bool mNeedsInitialProjectionRefresh = true;

    private struct ProjectionRefreshData
    {
        public bool HasItem;
        public string IconName;
        public int ItemCount;
        public string State;
    }

    public ModHopperProjector(
        Segment segment,
        long x,
        long y,
        long z,
        ushort cube,
        byte flags,
        ushort value,
        bool fromDisk)
        : base(
            eSegmentEntity.Mod,
            SpawnableObjectEnum.AutoSetFromName,
            x,
            y,
            z,
            cube,
            flags,
            value,
            Vector3.zero,
            segment)
    {
        mType = eSegmentEntity.Mod;
        mbNeedsUnityUpdate = true;
        mbNeedsLowFrequencyUpdate = true;
    }

    public override void SpawnGameObject()
    {
        if (mDeleted)
        {
            return;
        }

        // SegmentMeshRenderer can invoke this on a worker thread.
        mNeedsInitialProjectionRefresh = true;
        mbNeedsUnityUpdate = true;
        mbNeedsLowFrequencyUpdate = true;
    }

    public override void DropGameObject()
    {
        ReleaseProjection();
        base.DropGameObject();
    }

    public override void OnDelete()
    {
        mDeleted = true;
        IconSignsPlugin.ScheduleProjectorCleanup(this);
        base.OnDelete();
    }

    internal void CleanupDeletedVisuals()
    {
        mNeedsInitialProjectionRefresh = false;
        ReleaseProjection();
    }

    public override void UnityUpdate()
    {
        base.UnityUpdate();
        if (mDeleted)
        {
            return;
        }

        if (TryTakePendingProjectionRefresh(out ProjectionRefreshData refresh))
        {
            ApplyProjection(refresh);
        }
        else if (mNeedsInitialProjectionRefresh)
        {
            ApplyProjection(ReadProjectionRefresh());
            QueueRefresh();
        }
        else
        {
            EnsureProjection();
        }
    }

    public override void LowFrequencyUpdate()
    {
        base.LowFrequencyUpdate();
        if (mDeleted)
        {
            return;
        }

        UpdatePlayerDistanceInfo();
        ProjectionRefreshData refresh = ReadProjectionRefresh();
        if (mDeleted)
        {
            return;
        }

        PublishPendingProjectionRefresh(refresh);
        QueueRefresh();
    }

    private ProjectionRefreshData ReadProjectionRefresh()
    {
        if (!TryFindFirstAdjacentItem(out ItemBase item))
        {
            bool hasAdjacentHopper = HopperInventoryLookup.HasAdjacentHopper(
                mnX,
                mnY,
                mnZ);
            return new ProjectionRefreshData
            {
                State = hasAdjacentHopper
                    ? "Adjacent hopper(s) are empty."
                    : "No adjacent hopper was found."
            };
        }

        Util.GetIconAndCount(item, out string iconName, out _, out _);
        return new ProjectionRefreshData
        {
            HasItem = true,
            IconName = iconName,
            ItemCount = ItemManager.GetCurrentStackSize(item)
        };
    }

    private void ApplyProjection(ProjectionRefreshData refresh)
    {
        if (!EnsureProjection())
        {
            return;
        }

        mNeedsInitialProjectionRefresh = false;
        if (!refresh.HasItem)
        {
            ReportProjectionState(refresh.State);
            ShowEmptyProjection();
            return;
        }

        mLastProjectionState = null;
        string iconName = refresh.IconName;
        if (string.IsNullOrWhiteSpace(iconName))
        {
            HideProjection();
            ReportVisualError("The first item in the adjacent hopper has no icon key.");
            return;
        }

        if (!IconAtlasCatalog.TryGetUV(iconName, out Rect uv, out string atlasError))
        {
            HideProjection();
            ReportVisualError(atlasError);
            return;
        }

        Texture2D texture = IconAtlasCatalog.Texture;
        if (!IconAtlasVisual.TryGetMaterial(texture, out Material material, out string materialError))
        {
            HideProjection();
            ReportVisualError(materialError);
            return;
        }

        if (!HologramBeamVisual.TryGetMaterial(out Material beamMaterial, out string beamError))
        {
            HideProjection();
            ReportVisualError(beamError);
            return;
        }

        if (!string.Equals(mRenderedIcon, iconName, StringComparison.Ordinal))
        {
            IconAtlasVisual.SetQuadUV(mProjectionMesh, uv, texture, 1f, true, false);
            mRenderedIcon = iconName;
            Debug.Log(
                $"[Icon Signs] Hopper projector at ({mnX}, {mnY}, {mnZ}) is displaying '{iconName}'.");
        }

        mProjectionRenderer.sharedMaterial = material;
        mProjectionRenderer.enabled = true;
        mBeamRenderer.sharedMaterial = beamMaterial;
        mBeamRenderer.enabled = true;
        mLastVisualError = null;
        UpdateAmountLabel(refresh.ItemCount);
    }

    private void PublishPendingProjectionRefresh(ProjectionRefreshData refresh)
    {
        lock (mPendingProjectionRefreshLock)
        {
            mPendingProjectionRefresh = refresh;
            mHasPendingProjectionRefresh = true;
        }

        mbNeedsUnityUpdate = true;
    }

    private bool TryTakePendingProjectionRefresh(out ProjectionRefreshData refresh)
    {
        lock (mPendingProjectionRefreshLock)
        {
            if (!mHasPendingProjectionRefresh)
            {
                refresh = default(ProjectionRefreshData);
                return false;
            }

            refresh = mPendingProjectionRefresh;
            mHasPendingProjectionRefresh = false;
            return true;
        }
    }

    private void ShowEmptyProjection()
    {
        if (!HologramBeamVisual.TryGetMaterial(
                out Material beamMaterial,
                out string beamError))
        {
            HideProjection();
            ReportVisualError(beamError);
            return;
        }

        mRenderedIcon = null;
        mProjectionRenderer.enabled = false;
        mBeamRenderer.sharedMaterial = beamMaterial;
        mBeamRenderer.enabled = true;
        mLastVisualError = null;
        UpdateAmountLabel(0);
    }

    private bool EnsureProjection()
    {
        if (!EnsureAnchor())
        {
            return false;
        }

        if (mProjection != null
            && mProjectionMesh != null
            && mProjectionRenderer != null
            && mBeam != null
            && mBeamMesh != null
            && mBeamRenderer != null)
        {
            return true;
        }

        if (mProjection != null
            || mProjectionMesh != null
            || mBeam != null
            || mBeamMesh != null)
        {
            ReleaseProjection();
        }

        if (mAnchor == null)
        {
            return false;
        }

        Transform anchorTransform = mAnchor.transform;

        mBeam = new GameObject("MaddoScientisto.HopperProjectorBeam");
        mBeam.transform.SetParent(anchorTransform, false);
        mBeam.transform.localPosition = Vector3.up * BeamBaseOffset;
        mBeam.transform.localRotation = Quaternion.identity;
        mBeam.transform.localScale = IconAtlasVisual.GetLocalScaleForWorldSize(
            anchorTransform,
            Vector2.one);
        mBeamMesh = HologramBeamVisual.CreateFrustumMesh(
            "MaddoScientisto.HopperProjectorBeam",
            BeamBottomRadius,
            BeamTopRadius,
            BeamHeight);
        MeshFilter beamMeshFilter = mBeam.AddComponent<MeshFilter>();
        beamMeshFilter.sharedMesh = mBeamMesh;
        mBeamRenderer = mBeam.AddComponent<MeshRenderer>();
        mBeamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mBeamRenderer.receiveShadows = false;
        mBeamRenderer.allowOcclusionWhenDynamic = false;
        mBeamRenderer.enabled = false;

        mProjection = new GameObject("MaddoScientisto.HopperProjectorIcon");
        mProjection.transform.SetParent(anchorTransform, false);
        mProjection.transform.localPosition = Vector3.up
            * (BeamBaseOffset + BeamHeight + ProjectionSize * 0.5f + ProjectionLift);
        mProjection.transform.localRotation = Quaternion.identity;
        mProjection.transform.localScale = IconAtlasVisual.GetLocalScaleForWorldSize(
            anchorTransform,
            new Vector2(ProjectionSize, ProjectionSize));
        mProjection.AddComponent<HopperProjectorBillboard>();

        mProjectionMesh = IconAtlasVisual.CreateUnitQuad("MaddoScientisto.HopperProjectorIcon");
        MeshFilter meshFilter = mProjection.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = mProjectionMesh;
        mProjectionRenderer = mProjection.AddComponent<MeshRenderer>();
        mProjectionRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mProjectionRenderer.receiveShadows = false;
        mProjectionRenderer.allowOcclusionWhenDynamic = false;
        mProjectionRenderer.enabled = false;
        mNeedsInitialProjectionRefresh = true;
        return true;
    }

    private bool EnsureAnchor()
    {
        if (mAnchor != null)
        {
            return true;
        }

        WorldScript world = WorldScript.instance;
        if (world == null || world.mPlayerFrustrum == null)
        {
            ReportVisualError("Phoenix's world-coordinate transform is not available.");
            return false;
        }

        mAnchor = new GameObject("MaddoScientisto.HopperProjectorAnchor");
        mAnchor.transform.position = world.mPlayerFrustrum.GetCoordsToUnity(mnX, mnY, mnZ)
            + Vector3.one * 0.5f;
        mAnchor.transform.rotation = Quaternion.identity;
        mAnchor.transform.localScale = Vector3.one;
        mLastVisualError = null;
        return true;
    }

    private bool TryFindFirstAdjacentItem(out ItemBase item)
    {
        if (mSegment == null)
        {
            item = null;
            return false;
        }

        return HopperInventoryLookup.TryFindFirstAdjacentItem(
            mnX,
            mnY,
            mnZ,
            out item);
    }

    private void HideProjection()
    {
        if (mProjectionRenderer != null)
        {
            mProjectionRenderer.enabled = false;
        }

        if (mBeamRenderer != null)
        {
            mBeamRenderer.enabled = false;
        }

        if (mAmountLabelRoot != null)
        {
            mAmountLabelRoot.SetActive(false);
        }

        mRenderedIcon = null;
    }

    private void EnsureAmountLabel()
    {
        if (mAmountText != null || mProjection == null)
        {
            return;
        }

        GameObject amountObject = new GameObject(AmountLabelName);
        mAmountLabelRoot = amountObject;
        amountObject.transform.SetParent(mProjection.transform, false);
        amountObject.SetActive(false);

        Font amountFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (amountFont == null || amountFont.material == null)
        {
            ReportVisualError("A usable font and material are required for the projector amount label.");
            DestroyAmountLabel();
            return;
        }

        Material amountFontMaterial = amountFont.material;
        mAmountOutlineTexts = new TextMesh[AmountOutlineOffsets.Length];
        for (int i = 0; i < AmountOutlineOffsets.Length; i++)
        {
            mAmountOutlineTexts[i] = CreateAmountLabelText(
                $"{AmountLabelName}.Outline{i}",
                amountFont,
                amountFontMaterial,
                Color.black);
            if (mAmountOutlineTexts[i] == null)
            {
                DestroyAmountLabel();
                return;
            }
        }

        mAmountText = CreateAmountLabelText(
            $"{AmountLabelName}.Foreground",
            amountFont,
            amountFontMaterial,
            Color.white);
        if (mAmountText == null)
        {
            DestroyAmountLabel();
        }
    }

    private TextMesh CreateAmountLabelText(
        string objectName,
        Font font,
        Material fontMaterial,
        Color color)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(mAmountLabelRoot.transform, false);
        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.font = font;
        textMesh.alignment = TextAlignment.Left;
        textMesh.anchor = TextAnchor.LowerLeft;
        textMesh.fontSize = 48;
        textMesh.characterSize = AmountCharacterSize;
        textMesh.fontStyle = FontStyle.Bold;
        textMesh.richText = false;
        textMesh.color = color;

        Renderer textRenderer = textMesh.GetComponent<Renderer>();
        if (textRenderer == null)
        {
            ReportVisualError("Unity did not create a renderer for the projector amount label.");
            UnityEngine.Object.Destroy(textObject);
            return null;
        }

        textRenderer.sharedMaterial = fontMaterial;
        textRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        textRenderer.receiveShadows = false;
        textRenderer.allowOcclusionWhenDynamic = false;
        return textMesh;
    }

    private void DestroyAmountLabel()
    {
        if (mAmountLabelRoot != null)
        {
            mAmountLabelRoot.SetActive(false);
            UnityEngine.Object.Destroy(mAmountLabelRoot);
        }

        mAmountLabelRoot = null;
        mAmountText = null;
        mAmountOutlineTexts = null;
    }

    private void UpdateAmountLabel(int itemCount)
    {
        bool amountChanged = mRenderedAmountCount != itemCount;
        if (amountChanged)
        {
            DestroyAmountLabel();
        }

        EnsureAmountLabel();
        if (mAmountLabelRoot == null
            || mAmountText == null
            || mAmountOutlineTexts == null)
        {
            return;
        }

        bool showAmount = mBeamRenderer != null
            && mBeamRenderer.enabled
            && mProjection != null
            && mProjectionMesh != null;
        if (!showAmount)
        {
            mAmountLabelRoot.SetActive(false);
            return;
        }

        mAmountLabelRoot.SetActive(true);
        Bounds bounds = mProjectionMesh.bounds;
        const float padding = 0.02f;
        string label = $"x{itemCount}";
        Vector3 labelPosition = new Vector3(
            bounds.max.x - padding,
            bounds.min.y + padding,
            0.015f);
        mAmountText.text = label;
        mAmountText.transform.localPosition = labelPosition + Vector3.forward * 0.002f;
        mAmountText.transform.localRotation = Quaternion.identity;
        mAmountText.transform.localScale = new Vector3(-1f, 1f, 1f);
        for (int i = 0; i < mAmountOutlineTexts.Length; i++)
        {
            TextMesh outlineText = mAmountOutlineTexts[i];
            outlineText.text = label;
            outlineText.transform.localPosition = labelPosition + new Vector3(
                AmountOutlineOffsets[i].x * AmountOutlineOffset,
                AmountOutlineOffsets[i].y * AmountOutlineOffset,
                0f);
            outlineText.transform.localRotation = Quaternion.identity;
            outlineText.transform.localScale = new Vector3(-1f, 1f, 1f);
        }

        if (mRenderedAmountCount != itemCount)
        {
            mRenderedAmountCount = itemCount;
            Debug.Log(
                $"[Icon Signs] Hopper projector at ({mnX}, {mnY}, {mnZ}) amount is x{itemCount}.");
        }
    }

    private void ReportVisualError(string message)
    {
        if (string.Equals(mLastVisualError, message, StringComparison.Ordinal))
        {
            return;
        }

        mLastVisualError = message;
        Debug.LogError($"[Icon Signs] Hopper projector: {message}");
    }

    private void ReportProjectionState(string state)
    {
        if (string.Equals(mLastProjectionState, state, StringComparison.Ordinal))
        {
            return;
        }

        mLastProjectionState = state;
        Debug.Log($"[Icon Signs] Hopper projector at ({mnX}, {mnY}, {mnZ}): {state}");
    }

    private void ReleaseProjection()
    {
        if (mProjection != null)
        {
            UnityEngine.Object.Destroy(mProjection);
        }

        if (mBeam != null)
        {
            UnityEngine.Object.Destroy(mBeam);
        }

        if (mProjectionMesh != null)
        {
            UnityEngine.Object.Destroy(mProjectionMesh);
        }

        if (mBeamMesh != null)
        {
            UnityEngine.Object.Destroy(mBeamMesh);
        }

        if (mAnchor != null)
        {
            UnityEngine.Object.Destroy(mAnchor);
        }

        mAnchor = null;
        mBeam = null;
        mBeamMesh = null;
        mBeamRenderer = null;
        mProjection = null;
        mProjectionMesh = null;
        mProjectionRenderer = null;
        mAmountLabelRoot = null;
        mAmountText = null;
        mAmountOutlineTexts = null;
        mRenderedIcon = null;
        mRenderedAmountCount = int.MinValue;
        mLastVisualError = null;
        mLastProjectionState = null;
    }

    private void QueueRefresh()
    {
        mbNeedsLowFrequencyUpdate = true;
        if (mSegment == null)
        {
            return;
        }

        mSegment.mbNeedsLowFrequencyUpdate = true;
        WorldScript world = WorldScript.instance;
        if (!mSegment.mbIsQueuedForUpdate && world != null)
        {
            world.mSegmentUpdater.AddSegment(mSegment);
        }
    }
}

public sealed class HopperProjectorBillboard : MonoBehaviour
{
    private const float MinDirectionSqrMagnitude = 0.000001f;

    private void LateUpdate()
    {
        WorldScript world = WorldScript.instance;
        Camera playerCamera = world == null || world.localPlayerInstance == null
            ? null
            : world.localPlayerInstance.PlayerCamera;
        if (playerCamera == null)
        {
            return;
        }

        Vector3 direction = playerCamera.transform.position - transform.position;
        if (direction.sqrMagnitude <= MinDirectionSqrMagnitude)
        {
            return;
        }

        if (Vector3.Cross(direction, Vector3.up).sqrMagnitude
            <= MinDirectionSqrMagnitude)
        {
            direction = Vector3.ProjectOnPlane(
                -playerCamera.transform.forward,
                Vector3.up);
            if (direction.sqrMagnitude <= MinDirectionSqrMagnitude)
            {
                direction = Vector3.forward;
            }
        }

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
