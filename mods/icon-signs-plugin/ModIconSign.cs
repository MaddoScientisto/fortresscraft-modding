using System;
using System.IO;
using UnityEngine;

public sealed class ModIconSign : MachineEntity
{
    private const float FaceOffset = 0.03f;
    private const float FaceSurfaceMargin = 0.94f;

    private static Material sAtlasMaterial;
    private static Texture2D sAtlasTexture;

    private GameObject mIconFace;
    private Mesh mIconMesh;
    private MeshRenderer mIconRenderer;
    private Transform mFaceAnchor;
    private Vector3 mFaceLocalPosition;
    private Quaternion mFaceLocalRotation;
    private Vector3 mFaceLocalScale;
    private Vector2 mFaceWorldSize;
    private bool mFaceFlipHorizontal;
    private bool mFaceFlipVertical;
    private string mSelectedIcon;
    private string mRenderedIcon;
    private string mLastVisualError;
    private bool mSignFlagsNeedSave;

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

    public override void SpawnGameObject()
    {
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
        mbNeedsUnityUpdate = true;
    }

    public override void DropGameObject()
    {
        ReleaseIconFace();
        base.DropGameObject();
    }

    public override void UnityUpdate()
    {
        base.UnityUpdate();
        UpdateIconFace();
    }

    public override void LowFrequencyUpdate()
    {
        base.LowFrequencyUpdate();
        UpdatePlayerDistanceInfo();
        if (!mSignFlagsNeedSave || mSegment == null)
        {
            return;
        }

        mSegment.SetFlagsNoChecking(
            (int)(mnX % 16),
            (int)(mnY % 16),
            (int)(mnZ % 16),
            mFlags);
        mSegment.RequestDelayedSave();
        mSignFlagsNeedSave = false;
    }

    public override void Write(BinaryWriter writer)
    {
        writer.Write(mSelectedIcon ?? string.Empty);
    }

    public override void Read(BinaryReader reader, int entityVersion)
    {
        mSelectedIcon = reader.ReadString();
        mRenderedIcon = null;
        mbNeedsUnityUpdate = true;
    }

    public override bool ShouldSave()
    {
        return base.ShouldSave() || !string.IsNullOrEmpty(mSelectedIcon);
    }

    public override void MarkDirtyDelayed(eSegmentEntity entity)
    {
        RequestImmediateNetworkUpdate();
        base.MarkDirtyDelayed(entity);
    }

    public override void WriteNetworkUpdate(BinaryWriter writer)
    {
        writer.Write(mSelectedIcon != null);
        if (mSelectedIcon != null)
        {
            Write(writer);
        }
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
            mRenderedIcon = null;
            mbNeedsUnityUpdate = true;
        }
    }

    private void UpdateIconFace()
    {
        if (!TryGetSignFaceAnchor(out Transform faceAnchor))
        {
            return;
        }

        if (string.IsNullOrEmpty(mSelectedIcon))
        {
            HideIconFace();
            return;
        }

        if (!IconAtlasCatalog.TryGetUV(mSelectedIcon, out Rect uv, out string atlasError))
        {
            HideIconFace();
            ReportVisualError(atlasError);
            return;
        }

        EnsureIconFace(faceAnchor);

        Texture2D texture = IconAtlasCatalog.Texture;
        if (!TryGetAtlasMaterial(texture, out Material material, out string materialError))
        {
            HideIconFace();
            ReportVisualError(materialError);
            return;
        }

        if (!string.Equals(mRenderedIcon, mSelectedIcon, StringComparison.Ordinal))
        {
            SetIconUV(uv);
            mRenderedIcon = mSelectedIcon;
            Debug.Log(
                $"[Icon Signs] Rendering '{mSelectedIcon}' at {mIconFace.transform.position} " +
                $"on a {mFaceWorldSize.x:0.00} x {mFaceWorldSize.y:0.00} world-unit face " +
                $"anchored to '{mFaceAnchor.name}' with local scale {mIconFace.transform.localScale}; " +
                $"source cell {uv.width * texture.width:0.#} x {uv.height * texture.height:0.#} px, " +
                $"sampling {material.mainTexture.filterMode}.");
        }

        mIconRenderer.sharedMaterial = material;
        mIconRenderer.enabled = true;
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

        TextMesh textMesh = signObject.GetComponentInChildren<TextMesh>();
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
                ReportVisualError("The sign model has no renderer from which to size its face.");
                faceAnchor = null;
                return false;
            }

            faceAnchor = textMesh.transform;
            if (!TryGetModelFrontmostOffset(
                    signObject,
                    textMesh.transform.position,
                    textMesh.transform.forward,
                    out float backmostOffset,
                    out float frontmostOffset))
            {
                ReportVisualError("The sign model has no renderer from which to locate its front surface.");
                faceAnchor = null;
                return false;
            }

            bool useNegativeSide = Mathf.Abs(backmostOffset) <= Mathf.Abs(frontmostOffset);
            float faceOffset = useNegativeSide
                ? backmostOffset - FaceOffset
                : frontmostOffset + FaceOffset;
            Vector3 faceWorldPosition = textMesh.transform.position
                + textMesh.transform.forward * faceOffset;
            mFaceLocalPosition = textMesh.transform.InverseTransformPoint(faceWorldPosition);
            mFaceLocalRotation = useNegativeSide
                ? Quaternion.AngleAxis(180f, Vector3.up)
                : Quaternion.identity;
            mFaceFlipHorizontal = useNegativeSide;
        }
        else
        {
            faceAnchor = signObject.transform;
            if (!TryGetFallbackFacePosition(
                    signObject,
                    out mFaceLocalPosition,
                    out mFaceWorldSize))
            {
                ReportVisualError("The sign model has no renderer from which to locate its face.");
                faceAnchor = null;
                return false;
            }

            mFaceLocalRotation = Quaternion.identity;
            mFaceFlipHorizontal = false;
        }

        mFaceFlipVertical = true;
        mFaceLocalScale = GetWorldSizedFaceScale(faceAnchor, mFaceWorldSize);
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
            return;
        }

        DestroyIconVisual();
        mIconFace = new GameObject("MaddoScientisto.IconSignFace");
        mIconFace.transform.SetParent(faceAnchor, false);
        mIconFace.transform.localPosition = mFaceLocalPosition;
        mIconFace.transform.localRotation = mFaceLocalRotation;
        mIconFace.transform.localScale = mFaceLocalScale;

        mIconMesh = new Mesh
        {
            name = "MaddoScientisto.IconSignFace"
        };
        mIconMesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f)
        };
        mIconMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mIconMesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };
        mIconMesh.RecalculateNormals();
        mIconMesh.RecalculateBounds();

        MeshFilter meshFilter = mIconFace.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = mIconMesh;
        mIconRenderer = mIconFace.AddComponent<MeshRenderer>();
        mIconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mIconRenderer.receiveShadows = false;
        mIconRenderer.allowOcclusionWhenDynamic = false;
        mIconRenderer.enabled = false;
        mRenderedIcon = null;
    }

    private void SetIconUV(Rect uv)
    {
        float iconAspect = uv.width * IconAtlasCatalog.Texture.width
            / (uv.height * IconAtlasCatalog.Texture.height);
        float faceAspect = mFaceWorldSize.x / mFaceWorldSize.y;
        float width = 1f;
        float height = 1f;
        if (iconAspect > faceAspect)
        {
            height = faceAspect / iconAspect;
        }
        else
        {
            width = iconAspect / faceAspect;
        }

        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;
        float leftU = mFaceFlipHorizontal ? uv.xMax : uv.xMin;
        float rightU = mFaceFlipHorizontal ? uv.xMin : uv.xMax;
        float bottomV = mFaceFlipVertical ? uv.yMax : uv.yMin;
        float topV = mFaceFlipVertical ? uv.yMin : uv.yMax;
        mIconMesh.vertices = new[]
        {
            new Vector3(-halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, halfHeight, 0f),
            new Vector3(-halfWidth, halfHeight, 0f)
        };
        mIconMesh.uv = new[]
        {
            new Vector2(leftU, bottomV),
            new Vector2(rightU, bottomV),
            new Vector2(rightU, topV),
            new Vector2(leftU, topV)
        };
        mIconMesh.RecalculateBounds();
    }

    private static bool TryGetAtlasMaterial(
        Texture2D texture,
        out Material material,
        out string error)
    {
        if (texture == null)
        {
            material = null;
            error = "The icon atlas texture is unavailable.";
            return false;
        }

        if (sAtlasMaterial == null || sAtlasTexture != texture)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Transparent");
            }

            if (shader == null)
            {
                material = null;
                error = "Neither the Sprites/Default nor Unlit/Transparent shader is available.";
                return false;
            }

            sAtlasMaterial = new Material(shader);
            sAtlasMaterial.mainTexture = texture;
            sAtlasTexture = texture;
        }

        material = sAtlasMaterial;
        error = null;
        return true;
    }

    private void HideIconFace()
    {
        if (mIconRenderer != null)
        {
            mIconRenderer.enabled = false;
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
        mFaceFlipHorizontal = false;
        mFaceFlipVertical = false;
    }

    private void DestroyIconVisual()
    {
        if (mIconFace != null)
        {
            UnityEngine.Object.Destroy(mIconFace);
        }

        if (mIconMesh != null)
        {
            UnityEngine.Object.Destroy(mIconMesh);
        }

        mIconFace = null;
        mIconMesh = null;
        mIconRenderer = null;
        mRenderedIcon = null;
    }

    private static Vector3 GetWorldSizedFaceScale(Transform parent, Vector2 faceSize)
    {
        Vector3 parentScale = parent.lossyScale;
        float xScale = Mathf.Abs(parentScale.x);
        float yScale = Mathf.Abs(parentScale.y);
        float zScale = Mathf.Abs(parentScale.z);
        if (xScale <= Mathf.Epsilon || yScale <= Mathf.Epsilon)
        {
            return Vector3.one;
        }

        return new Vector3(
            faceSize.x / xScale,
            faceSize.y / yScale,
            zScale <= Mathf.Epsilon ? 1f : 1f / zScale);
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
