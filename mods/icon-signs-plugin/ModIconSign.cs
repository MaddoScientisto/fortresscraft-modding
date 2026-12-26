using System;
using System.IO;
using UnityEngine;

public sealed class ModIconSign : MachineEntity
{
    private const float FaceOffset = 0.03f;
    private const float FaceSurfaceMargin = 0.94f;
    private const float MinOrientationDirectionSqrMagnitude = 0.000001f;
    private const string AmountLabelName = "MaddoScientisto.IconSignCount";
    private const float AmountCharacterSize = 0.045f;
    private const float AmountOutlineOffset = 0.006f;
    private const int CurrentVersion = 1;
    private static readonly Vector2[] AmountOutlineOffsets =
    {
        new Vector2(-1f, 0f),
        new Vector2(1f, 0f),
        new Vector2(0f, -1f),
        new Vector2(0f, 1f)
    };

    private struct HopperRefreshData
    {
        public bool HasItem;
        public string IconName;
        public int ItemCount;
    }

    private GameObject mIconFace;
    private Mesh mIconMesh;
    private MeshRenderer mIconRenderer;
    private GameObject mAmountLabelRoot;
    private TextMesh mAmountText;
    private TextMesh[] mAmountOutlineTexts;
    private Transform mFaceAnchor;
    private Vector3 mFaceLocalPosition;
    private Quaternion mFaceLocalRotation;
    private Vector3 mFaceLocalScale;
    private Vector2 mFaceWorldSize;
    private bool mFaceFlipVertical;
    private string mSelectedIcon;
    private string mHopperIcon;
    private int mHopperItemCount;
    private string mRenderedIcon;
    private string mLastVisualError;
    private GameObject mUprightModel;
    private Quaternion mOriginalFaceRotationRelativeToModel = Quaternion.identity;
    private bool mHasOriginalFaceRotation;
    private bool mUprightMode;
    private volatile bool mHopperMode;
    private bool mNeedsInitialHopperRefresh;
    private bool mFaceNeedsRetry;
    private bool mSignFlagsNeedSave;
    private readonly object mPendingHopperRefreshLock = new object();
    private HopperRefreshData mPendingHopperRefresh;
    private bool mHasPendingHopperRefresh;

    public ModIconSign(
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
            SpawnableObjectEnum.Sign,
            x,
            y,
            z,
            cube,
            flags,
            value,
            Vector3.zero,
            segment)
    {
        if (!fromDisk)
        {
            switch (flags)
            {
                case 208:
                    mFlags = 80;
                    mSignFlagsNeedSave = true;
                    break;
                case 136:
                    mFlags = 8;
                    mSignFlagsNeedSave = true;
                    break;
                case 96:
                    mFlags = 224;
                    mSignFlagsNeedSave = true;
                    break;
                case 4:
                    mFlags = 132;
                    mSignFlagsNeedSave = true;
                    break;
            }
        }

        mbNeedsUnityUpdate = true;
        mbNeedsLowFrequencyUpdate = true;
    }

    public string SelectedIcon => mSelectedIcon;

    public bool UprightMode => mUprightMode;

    public bool HopperMode => mHopperMode;

    public bool HasAdjacentHopper()
    {
        return mSegment != null
            && HopperInventoryLookup.HasAdjacentHopper(mnX, mnY, mnZ);
    }

    public bool TrySetIcon(string iconName)
    {
        if (string.IsNullOrWhiteSpace(iconName))
        {
            Debug.LogWarning("[Icon Signs] Ignored an empty icon selection.");
            return false;
        }

        if (!IconAtlasCatalog.TryGetUV(iconName, out _, out string error))
        {
            Debug.LogError($"[Icon Signs] Cannot select '{iconName}': {error}");
            return false;
        }

        if (!string.Equals(mSelectedIcon, iconName, StringComparison.Ordinal))
        {
            mSelectedIcon = iconName;
            MarkDirtyDelayed(eSegmentEntity.Mod);
        }

        mbNeedsUnityUpdate = true;
        UpdateIconFace();
        return true;
    }

    public bool TrySetUprightMode(bool enabled)
    {
        if (mUprightMode == enabled)
        {
            return true;
        }

        mUprightMode = enabled;
        MarkDirtyDelayed(eSegmentEntity.Mod);
        ApplyUprightOrientation();
        ReleaseIconFace();
        mbNeedsUnityUpdate = true;
        UpdateIconFace();
        return true;
    }

    public bool TrySetHopperMode(bool enabled)
    {
        if (enabled && !HasAdjacentHopper())
        {
            return false;
        }

        if (mHopperMode == enabled)
        {
            return true;
        }

        mHopperMode = enabled;
        mNeedsInitialHopperRefresh = false;
        mHopperIcon = null;
        mHopperItemCount = 0;
        MarkDirtyDelayed(eSegmentEntity.Mod);
        mbNeedsUnityUpdate = true;
        RefreshHopperIcon();
        UpdateIconFace();
        QueueLowFrequencyUpdate();
        return true;
    }

    public override void SpawnGameObject()
    {
        RestoreOriginalOrientation();
        ReleaseIconFace();
        if (DoNotSpawn)
        {
            return;
        }

        mWrapper = SpawnableObjectManagerScript.instance.SpawnObject(
            eGameObjectWrapperType.StaticModel,
            SpawnableObjectEnum.Sign,
            mnX,
            mnY,
            mnZ,
            mFlags,
            null);
        mUprightModel = null;
        mHasOriginalFaceRotation = false;
        mOriginalFaceRotationRelativeToModel = Quaternion.identity;
        ApplyUprightOrientation();
        mNeedsInitialHopperRefresh = mHopperMode;
        if (mHopperMode)
        {
            mHopperIcon = null;
            mHopperItemCount = 0;
            QueueLowFrequencyUpdate();
        }

        mbNeedsUnityUpdate = true;
    }

    public override void DropGameObject()
    {
        RestoreOriginalOrientation();
        ReleaseIconFace();
        base.DropGameObject();
    }

    public override void OnUpdateRotation(byte newFlags)
    {
        base.OnUpdateRotation(newFlags);
        mbNeedsUnityUpdate = true;
    }

    public override void UnityUpdate()
    {
        base.UnityUpdate();
        if (TryTakePendingHopperRefresh(out HopperRefreshData refresh))
        {
            mNeedsInitialHopperRefresh = false;
            ApplyHopperRefresh(refresh);
        }
        else if (mNeedsInitialHopperRefresh)
        {
            mNeedsInitialHopperRefresh = false;
            RefreshHopperIcon();
        }

        UpdateIconFace();
    }

    public override void LowFrequencyUpdate()
    {
        base.LowFrequencyUpdate();
        UpdatePlayerDistanceInfo();

        if (mSignFlagsNeedSave && mSegment != null)
        {
            mSegment.SetFlagsNoChecking(
                (int)(mnX % 16),
                (int)(mnY % 16),
                (int)(mnZ % 16),
                mFlags);
            mSegment.RequestDelayedSave();
            mSignFlagsNeedSave = false;
        }

        if (mHopperMode)
        {
            PublishPendingHopperRefresh(ReadHopperRefresh());
        }

        if (mHopperMode || mFaceNeedsRetry)
        {
            mbNeedsUnityUpdate = true;
            QueueLowFrequencyUpdate();
        }
    }

    public override void Write(BinaryWriter writer)
    {
        writer.Write(mSelectedIcon ?? string.Empty);
        writer.Write(mUprightMode);
        writer.Write(mHopperMode);
    }

    public override int GetVersion()
    {
        return CurrentVersion;
    }

    public override void Read(BinaryReader reader, int entityVersion)
    {
        mSelectedIcon = reader.ReadString();
        mUprightMode = entityVersion >= 1 && reader.ReadBoolean();
        mHopperMode = entityVersion >= 1 && reader.ReadBoolean();
        mHopperIcon = null;
        mHopperItemCount = 0;
        mRenderedIcon = null;
        mLastVisualError = null;
        mNeedsInitialHopperRefresh = mHopperMode;
        mbNeedsUnityUpdate = true;
        if (mHopperMode)
        {
            QueueLowFrequencyUpdate();
        }
    }

    public override bool ShouldSave()
    {
        return base.ShouldSave()
            || !string.IsNullOrEmpty(mSelectedIcon)
            || mUprightMode
            || mHopperMode;
    }

    public override void MarkDirtyDelayed(eSegmentEntity entity)
    {
        RequestImmediateNetworkUpdate();
        base.MarkDirtyDelayed(entity);
    }

    public override void WriteNetworkUpdate(BinaryWriter writer)
    {
        writer.Write(true);
        Write(writer);
    }

    public override void ReadNetworkUpdate(BinaryReader reader)
    {
        if (reader.ReadBoolean())
        {
            Read(reader, GetVersion());
        }
        else
        {
            mSelectedIcon = null;
            mHopperIcon = null;
            mHopperItemCount = 0;
            mUprightMode = false;
            mHopperMode = false;
            mNeedsInitialHopperRefresh = false;
            mRenderedIcon = null;
            mbNeedsUnityUpdate = true;
        }
    }

    private void UpdateIconFace()
    {
        ApplyUprightOrientation();
        string iconName = mHopperMode ? mHopperIcon : mSelectedIcon;
        if (string.IsNullOrEmpty(iconName))
        {
            mFaceNeedsRetry = false;
            HideIconFace();
            return;
        }

        if (!TryGetSignFaceAnchor(out Transform faceAnchor))
        {
            mFaceNeedsRetry = true;
            QueueLowFrequencyUpdate();
            return;
        }

        mFaceNeedsRetry = false;

        if (!IconAtlasCatalog.TryGetUV(iconName, out Rect uv, out string atlasError))
        {
            HideIconFace();
            ReportVisualError(atlasError);
            return;
        }

        EnsureIconFace(faceAnchor);

        Texture2D texture = IconAtlasCatalog.Texture;
        if (!IconAtlasVisual.TryGetMaterial(texture, out Material material, out string materialError))
        {
            HideIconFace();
            ReportVisualError(materialError);
            return;
        }

        if (!string.Equals(mRenderedIcon, iconName, StringComparison.Ordinal))
        {
            SetIconUV(uv);
            mRenderedIcon = iconName;
            Debug.Log(
                $"[Icon Signs] Rendering '{iconName}' at {mIconFace.transform.position} " +
                $"on a {mFaceWorldSize.x:0.00} x {mFaceWorldSize.y:0.00} world-unit face " +
                $"anchored to '{mFaceAnchor.name}' with local scale {mIconFace.transform.localScale}; " +
                $"source cell {uv.width * texture.width:0.#} x {uv.height * texture.height:0.#} px, " +
                $"sampling {material.mainTexture.filterMode}.");
        }

        mIconRenderer.sharedMaterial = material;
        mIconRenderer.enabled = true;
        UpdateAmountLabel();
        mLastVisualError = null;
    }

    private bool TryGetSignFaceAnchor(out Transform faceAnchor)
    {
        if (mFaceAnchor != null)
        {
            faceAnchor = mFaceAnchor;
            return true;
        }

        faceAnchor = null;
        if (mWrapper == null || mWrapper.mGameObjectList == null || mWrapper.mGameObjectList.Count == 0)
        {
            return false;
        }

        GameObject signObject = mWrapper.mGameObjectList[0];
        if (signObject == null)
        {
            return false;
        }

        TextMesh textMesh = GetSignTextMesh(signObject);
        if (textMesh != null)
        {
            textMesh.text = string.Empty;
            Renderer textRenderer = textMesh.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                textRenderer.enabled = false;
            }

            if (!TryGetSignSurfaceSize(
                    signObject,
                    textMesh.transform.right,
                    textMesh.transform.up,
                    out mFaceWorldSize))
            {
                faceAnchor = null;
                return false;
            }

            faceAnchor = textMesh.transform;
            Vector3 faceNormal = -textMesh.transform.forward;
            if (!TryGetModelFrontmostOffset(
                    signObject,
                    textMesh.transform.position,
                    faceNormal,
                    out _,
                    out float frontmostOffset))
            {
                faceAnchor = null;
                return false;
            }

            float faceOffset = frontmostOffset + FaceOffset;
            Vector3 faceWorldPosition = textMesh.transform.position
                + faceNormal * faceOffset;
            mFaceLocalPosition = textMesh.transform.InverseTransformPoint(faceWorldPosition);
            mFaceLocalRotation = Quaternion.AngleAxis(180f, Vector3.up);
        }
        else
        {
            faceAnchor = signObject.transform;
            if (!TryGetFallbackFacePosition(
                    signObject,
                    out mFaceLocalPosition,
                    out mFaceWorldSize))
            {
                faceAnchor = null;
                return false;
            }

            mFaceLocalRotation = Quaternion.identity;
        }

        mFaceFlipVertical = !mUprightMode;
        mFaceLocalScale = IconAtlasVisual.GetLocalScaleForWorldSize(faceAnchor, mFaceWorldSize);
        mFaceAnchor = faceAnchor;
        return true;
    }

    private void EnsureIconFace(Transform faceAnchor)
    {
        if (mIconFace != null
            && mIconFace.transform.parent == faceAnchor
            && mIconMesh != null
            && mIconRenderer != null)
        {
            mIconFace.transform.localPosition = mFaceLocalPosition;
            mIconFace.transform.localRotation = mFaceLocalRotation;
            mIconFace.transform.localScale = mFaceLocalScale;
            EnsureAmountLabel();
            return;
        }

        DestroyIconVisual();
        mIconFace = new GameObject("MaddoScientisto.IconSignFace");
        mIconFace.transform.SetParent(faceAnchor, false);
        mIconFace.transform.localPosition = mFaceLocalPosition;
        mIconFace.transform.localRotation = mFaceLocalRotation;
        mIconFace.transform.localScale = mFaceLocalScale;

        mIconMesh = IconAtlasVisual.CreateUnitQuad("MaddoScientisto.IconSignFace");

        MeshFilter meshFilter = mIconFace.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = mIconMesh;
        mIconRenderer = mIconFace.AddComponent<MeshRenderer>();
        mIconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mIconRenderer.receiveShadows = false;
        mIconRenderer.allowOcclusionWhenDynamic = false;
        mIconRenderer.enabled = false;
        mRenderedIcon = null;
        EnsureAmountLabel();
    }

    private TextMesh GetSignTextMesh(GameObject signObject)
    {
        TextMesh[] textMeshes = signObject.GetComponentsInChildren<TextMesh>(true);
        foreach (TextMesh textMesh in textMeshes)
        {
            if (textMesh == null
                || textMesh.gameObject.name.StartsWith(
                    AmountLabelName,
                    StringComparison.Ordinal)
                || (mIconFace != null
                    && (textMesh.transform == mIconFace.transform
                        || textMesh.transform.IsChildOf(mIconFace.transform))))
            {
                continue;
            }

            return textMesh;
        }

        return null;
    }

    private void EnsureAmountLabel()
    {
        if (mAmountText != null || mIconFace == null)
        {
            return;
        }

        GameObject amountObject = new GameObject(AmountLabelName);
        mAmountLabelRoot = amountObject;
        amountObject.transform.SetParent(mIconFace.transform, false);
        amountObject.SetActive(false);

        TextMesh signText = mFaceAnchor != null ? mFaceAnchor.GetComponent<TextMesh>() : null;
        Font amountFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (amountFont == null && signText != null)
        {
            amountFont = signText.font;
        }

        if (amountFont == null || amountFont.material == null)
        {
            ReportVisualError("A usable font and material are required for the hopper amount label.");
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
            return;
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
            ReportVisualError("Unity did not create a renderer for the hopper amount label.");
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

    private void UpdateAmountLabel()
    {
        if (mAmountLabelRoot == null || mAmountText == null)
        {
            return;
        }

        string label = $"x{mHopperItemCount}";
        if (!string.Equals(mAmountText.text, label, StringComparison.Ordinal))
        {
            DestroyAmountLabel();
            EnsureAmountLabel();
            if (mAmountLabelRoot == null
                || mAmountText == null
                || mAmountOutlineTexts == null)
            {
                return;
            }
        }

        bool showAmount = mHopperMode
            && mHopperItemCount > 0
            && mIconRenderer != null
            && mIconRenderer.enabled
            && mIconMesh != null;
        mAmountLabelRoot.SetActive(showAmount);
        if (!showAmount)
        {
            return;
        }

        Bounds bounds = mIconMesh.bounds;
        const float padding = 0.035f;
        Vector3 labelPosition = new Vector3(
            bounds.min.x + padding,
            bounds.min.y + padding,
            0.015f);
        mAmountText.text = label;
        mAmountText.transform.localPosition = labelPosition + Vector3.forward * 0.002f;
        mAmountText.transform.localRotation = Quaternion.identity;
        mAmountText.transform.localScale = Vector3.one;
        for (int i = 0; i < mAmountOutlineTexts.Length; i++)
        {
            TextMesh outlineText = mAmountOutlineTexts[i];
            outlineText.text = label;
            outlineText.transform.localPosition = labelPosition + new Vector3(
                AmountOutlineOffsets[i].x * AmountOutlineOffset,
                AmountOutlineOffsets[i].y * AmountOutlineOffset,
                0f);
            outlineText.transform.localRotation = Quaternion.identity;
            outlineText.transform.localScale = Vector3.one;
        }
    }

    private void SetIconUV(Rect uv)
    {
        IconAtlasVisual.SetQuadUV(
            mIconMesh,
            uv,
            IconAtlasCatalog.Texture,
            mFaceWorldSize.x / mFaceWorldSize.y,
            true,
            mFaceFlipVertical);
    }

    private void HideIconFace()
    {
        if (mIconRenderer != null)
        {
            mIconRenderer.enabled = false;
        }

        if (mAmountLabelRoot != null)
        {
            mAmountLabelRoot.SetActive(false);
        }
    }

    private void ReleaseIconFace()
    {
        DestroyIconVisual();
        mFaceAnchor = null;
        mFaceLocalPosition = Vector3.zero;
        mFaceLocalRotation = Quaternion.identity;
        mFaceLocalScale = Vector3.zero;
        mFaceWorldSize = Vector2.zero;
        mFaceFlipVertical = false;
        mFaceNeedsRetry = false;
    }

    private void DestroyIconVisual()
    {
        if (mIconFace != null)
        {
            mIconFace.SetActive(false);
            UnityEngine.Object.Destroy(mIconFace);
        }

        if (mIconMesh != null)
        {
            UnityEngine.Object.Destroy(mIconMesh);
        }

        mIconFace = null;
        mIconMesh = null;
        mIconRenderer = null;
        mAmountLabelRoot = null;
        mAmountText = null;
        mAmountOutlineTexts = null;
        mRenderedIcon = null;
    }

    private bool TryGetSignObject(out GameObject signObject)
    {
        signObject = null;
        if (mWrapper == null
            || mWrapper.mGameObjectList == null
            || mWrapper.mGameObjectList.Count == 0)
        {
            return false;
        }

        signObject = mWrapper.mGameObjectList[0];
        return signObject != null;
    }

    private void ApplyUprightOrientation()
    {
        if (!TryGetSignObject(out GameObject signObject))
        {
            return;
        }

        if (mUprightModel != signObject)
        {
            mUprightModel = signObject;
            mOriginalFaceRotationRelativeToModel = Quaternion.identity;
            mHasOriginalFaceRotation = false;
        }

        TextMesh signText = GetSignTextMesh(signObject);
        if (!mHasOriginalFaceRotation && signText != null)
        {
            mOriginalFaceRotationRelativeToModel = Quaternion.Inverse(
                signObject.transform.rotation)
                * signText.transform.rotation;
            mHasOriginalFaceRotation = true;
        }

        Quaternion nativeModelRotation = SegmentCustomRenderer.GetRotationQuaternion(mFlags);
        if (!mUprightMode)
        {
            signObject.transform.rotation = nativeModelRotation;
            return;
        }

        Quaternion faceRotationRelativeToModel = mHasOriginalFaceRotation
            ? mOriginalFaceRotationRelativeToModel
            : Quaternion.identity;
        Quaternion originalFaceRotation = nativeModelRotation
            * faceRotationRelativeToModel;
        Vector3 forward = Vector3.ProjectOnPlane(
            originalFaceRotation * Vector3.forward,
            Vector3.up);
        float forwardSqrMagnitude = forward.sqrMagnitude;
        if (!IsFinite(forwardSqrMagnitude)
            || forwardSqrMagnitude <= MinOrientationDirectionSqrMagnitude)
        {
            forward = Vector3.ProjectOnPlane(
                originalFaceRotation * Vector3.right,
                Vector3.up);
            forwardSqrMagnitude = forward.sqrMagnitude;
        }

        if (!IsFinite(forwardSqrMagnitude)
            || forwardSqrMagnitude <= MinOrientationDirectionSqrMagnitude)
        {
            forward = Vector3.forward;
        }

        Quaternion uprightFaceRotation = Quaternion.LookRotation(forward, Vector3.up);
        signObject.transform.rotation = uprightFaceRotation
            * Quaternion.Inverse(faceRotationRelativeToModel);
    }

    private void RestoreOriginalOrientation()
    {
        if (mUprightModel != null)
        {
            mUprightModel.transform.rotation =
                SegmentCustomRenderer.GetRotationQuaternion(mFlags);
        }

        mUprightModel = null;
        mHasOriginalFaceRotation = false;
        mOriginalFaceRotationRelativeToModel = Quaternion.identity;
    }

    private void RefreshHopperIcon()
    {
        ApplyHopperRefresh(ReadHopperRefresh());
    }

    private HopperRefreshData ReadHopperRefresh()
    {
        string iconName = null;
        int itemCount = 0;
        bool hasItem = false;
        if (mHopperMode
            && mSegment != null
            && HopperInventoryLookup.TryFindFirstAdjacentItem(
                mnX,
                mnY,
                mnZ,
                out ItemBase item))
        {
            hasItem = true;
            Util.GetIconAndCount(item, out iconName, out _, out _);
            itemCount = ItemManager.GetCurrentStackSize(item);
        }

        return new HopperRefreshData
        {
            HasItem = hasItem,
            IconName = iconName,
            ItemCount = itemCount
        };
    }

    private void ApplyHopperRefresh(HopperRefreshData refresh)
    {
        if (!mHopperMode)
        {
            return;
        }

        string iconName = refresh.IconName;
        if (refresh.HasItem && string.IsNullOrWhiteSpace(iconName))
        {
            ReportVisualError("The first item in the adjacent hopper has no icon key.");
            iconName = null;
        }

        if (string.Equals(mHopperIcon, iconName, StringComparison.Ordinal)
            && mHopperItemCount == refresh.ItemCount)
        {
            return;
        }

        mHopperIcon = iconName;
        mHopperItemCount = refresh.ItemCount;
    }

    private void PublishPendingHopperRefresh(HopperRefreshData refresh)
    {
        lock (mPendingHopperRefreshLock)
        {
            mPendingHopperRefresh = refresh;
            mHasPendingHopperRefresh = true;
        }

        mbNeedsUnityUpdate = true;
    }

    private bool TryTakePendingHopperRefresh(out HopperRefreshData refresh)
    {
        lock (mPendingHopperRefreshLock)
        {
            if (!mHasPendingHopperRefresh)
            {
                refresh = default(HopperRefreshData);
                return false;
            }

            refresh = mPendingHopperRefresh;
            mHasPendingHopperRefresh = false;
            return true;
        }
    }

    private void QueueLowFrequencyUpdate()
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

    private static bool TryGetFallbackFacePosition(
        GameObject signObject,
        out Vector3 localPosition,
        out Vector2 faceSize)
    {
        localPosition = Vector3.zero;
        Transform signTransform = signObject.transform;
        if (!TryGetSignSurfaceSize(
                signObject,
                signTransform.right,
                signTransform.up,
                out faceSize))
        {
            return false;
        }

        Renderer[] renderers = signObject.GetComponentsInChildren<Renderer>();

        Vector3 origin = signTransform.position;
        Vector3 forward = signTransform.forward;
        Vector3 up = signTransform.up;
        float minForward = float.PositiveInfinity;
        float maxForward = float.NegativeInfinity;
        float minUp = float.PositiveInfinity;
        float maxUp = float.NegativeInfinity;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            Bounds bounds = renderer.bounds;
            Vector3 extents = bounds.extents;
            float forwardRadius = Mathf.Abs(forward.x) * extents.x
                + Mathf.Abs(forward.y) * extents.y
                + Mathf.Abs(forward.z) * extents.z;
            float upRadius = Mathf.Abs(up.x) * extents.x
                + Mathf.Abs(up.y) * extents.y
                + Mathf.Abs(up.z) * extents.z;
            float forwardCenter = Vector3.Dot(bounds.center - origin, forward);
            float upCenter = Vector3.Dot(bounds.center - origin, up);

            minForward = Mathf.Min(minForward, forwardCenter - forwardRadius);
            maxForward = Mathf.Max(maxForward, forwardCenter + forwardRadius);
            minUp = Mathf.Min(minUp, upCenter - upRadius);
            maxUp = Mathf.Max(maxUp, upCenter + upRadius);
        }

        if (float.IsInfinity(minForward)
            || float.IsInfinity(maxForward)
            || float.IsInfinity(minUp)
            || float.IsInfinity(maxUp))
        {
            return false;
        }

        float faceHeight = Mathf.Lerp(minUp, maxUp, 0.72f);
        Vector3 facePosition = origin
            + forward * (maxForward + FaceOffset)
            + up * faceHeight;
        localPosition = signTransform.InverseTransformPoint(facePosition);
        return IsFinite(localPosition.x) && IsFinite(localPosition.y) && IsFinite(localPosition.z);
    }

    private static bool TryGetSignSurfaceSize(
        GameObject signObject,
        Vector3 faceRight,
        Vector3 faceUp,
        out Vector2 faceSize)
    {
        faceSize = Vector2.zero;
        Renderer[] renderers = signObject.GetComponentsInChildren<Renderer>();
        float largestArea = 0f;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || renderer.GetComponent<TextMesh>() != null)
            {
                continue;
            }

            Bounds bounds = renderer.bounds;
            Vector3 extents = bounds.extents;
            float width = 2f * (
                Mathf.Abs(faceRight.x) * extents.x
                + Mathf.Abs(faceRight.y) * extents.y
                + Mathf.Abs(faceRight.z) * extents.z);
            float height = 2f * (
                Mathf.Abs(faceUp.x) * extents.x
                + Mathf.Abs(faceUp.y) * extents.y
                + Mathf.Abs(faceUp.z) * extents.z);
            float area = width * height;
            if (width <= 0.01f || height <= 0.01f || area <= largestArea)
            {
                continue;
            }

            largestArea = area;
            faceSize = new Vector2(width, height) * FaceSurfaceMargin;
        }

        return largestArea > 0f;
    }

    private static bool TryGetModelFrontmostOffset(
        GameObject signObject,
        Vector3 referencePosition,
        Vector3 faceNormal,
        out float backmostOffset,
        out float frontmostOffset)
    {
        backmostOffset = float.PositiveInfinity;
        frontmostOffset = float.NegativeInfinity;
        Renderer[] renderers = signObject.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || renderer.GetComponent<TextMesh>() != null)
            {
                continue;
            }

            Bounds bounds = renderer.bounds;
            Vector3 extents = bounds.extents;
            float radius = Mathf.Abs(faceNormal.x) * extents.x
                + Mathf.Abs(faceNormal.y) * extents.y
                + Mathf.Abs(faceNormal.z) * extents.z;
            float centerOffset = Vector3.Dot(bounds.center - referencePosition, faceNormal);
            backmostOffset = Mathf.Min(backmostOffset, centerOffset - radius);
            frontmostOffset = Mathf.Max(frontmostOffset, centerOffset + radius);
        }

        return !float.IsPositiveInfinity(backmostOffset)
            && !float.IsNegativeInfinity(frontmostOffset)
            && IsFinite(backmostOffset)
            && IsFinite(frontmostOffset);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void ReportVisualError(string message)
    {
        if (!string.Equals(mLastVisualError, message, StringComparison.Ordinal))
        {
            Debug.LogError($"[Icon Signs] Sign at ({mnX}, {mnY}, {mnZ}) could not display its icon: {message}");
            mLastVisualError = message;
        }
    }
}
