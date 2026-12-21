using UnityEngine;

internal static class IconAtlasVisual
{
    private static Material sAtlasMaterial;
    private static Texture2D sAtlasTexture;

    public static bool TryGetMaterial(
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

    public static Mesh CreateUnitQuad(string meshName)
    {
        Mesh mesh = new Mesh
        {
            name = meshName
        };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public static void SetQuadUV(
        Mesh mesh,
        Rect uv,
        Texture2D texture,
        float faceAspect,
        bool flipHorizontal,
        bool flipVertical)
    {
        float iconAspect = uv.width * texture.width
            / (uv.height * texture.height);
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
        float leftU = flipHorizontal ? uv.xMax : uv.xMin;
        float rightU = flipHorizontal ? uv.xMin : uv.xMax;
        float bottomV = flipVertical ? uv.yMax : uv.yMin;
        float topV = flipVertical ? uv.yMin : uv.yMax;
        mesh.vertices = new[]
        {
            new Vector3(-halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, -halfHeight, 0f),
            new Vector3(halfWidth, halfHeight, 0f),
            new Vector3(-halfWidth, halfHeight, 0f)
        };
        mesh.uv = new[]
        {
            new Vector2(leftU, bottomV),
            new Vector2(rightU, bottomV),
            new Vector2(rightU, topV),
            new Vector2(leftU, topV)
        };
        mesh.RecalculateBounds();
    }

    public static Vector3 GetLocalScaleForWorldSize(Transform parent, Vector2 size)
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
            size.x / xScale,
            size.y / yScale,
            zScale <= Mathf.Epsilon ? 1f : 1f / zScale);
    }
}
