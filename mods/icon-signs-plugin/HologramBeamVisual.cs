using UnityEngine;

internal static class HologramBeamVisual
{
    private const int SegmentCount = 32;
    private static readonly Color BeamColor = new Color(0.12f, 0.66f, 1f, 0.24f);
    private static Material sBeamMaterial;

    public static Mesh CreateFrustumMesh(
        string meshName,
        float bottomRadius,
        float topRadius,
        float height)
    {
        var vertices = new Vector3[SegmentCount * 2];
        var uv = new Vector2[SegmentCount * 2];
        var triangles = new int[SegmentCount * 6];

        for (int i = 0; i < SegmentCount; i++)
        {
            float angle = 2f * Mathf.PI * i / SegmentCount;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            vertices[i * 2] = new Vector3(x * bottomRadius, 0f, z * bottomRadius);
            vertices[i * 2 + 1] = new Vector3(x * topRadius, height, z * topRadius);
            uv[i * 2] = new Vector2((float)i / SegmentCount, 0f);
            uv[i * 2 + 1] = new Vector2((float)i / SegmentCount, 1f);

            int next = (i + 1) % SegmentCount;
            int triangleOffset = i * 6;
            triangles[triangleOffset] = i * 2;
            triangles[triangleOffset + 1] = i * 2 + 1;
            triangles[triangleOffset + 2] = next * 2 + 1;
            triangles[triangleOffset + 3] = i * 2;
            triangles[triangleOffset + 4] = next * 2 + 1;
            triangles[triangleOffset + 5] = next * 2;
        }

        var mesh = new Mesh
        {
            name = meshName,
            vertices = vertices,
            uv = uv,
            triangles = triangles
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    public static bool TryGetMaterial(out Material material, out string error)
    {
        if (sBeamMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Transparent");
            }

            if (shader == null)
            {
                material = null;
                error = "Neither the Sprites/Default nor Unlit/Transparent shader is available for the hologram beam.";
                return false;
            }

            sBeamMaterial = new Material(shader)
            {
                name = "MaddoScientisto.HopperProjectorBeam",
                mainTexture = Texture2D.whiteTexture,
                color = BeamColor,
                renderQueue = 3000
            };
        }

        material = sBeamMaterial;
        error = null;
        return true;
    }
}
