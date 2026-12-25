using UnityEngine;
using UnityEngine.Rendering;

namespace BookCurlSample
{
    /// <summary>Double-sided, subdivided page with separate recto/verso materials.</summary>
    internal sealed class BookPageMesh
    {
        public readonly GameObject Object;
        public readonly Mesh Mesh;
        private readonly MeshRenderer renderer;
        private readonly Material frontMaterial, backMaterial;
        private readonly Vector3[] vertices;
        private readonly Vector2[] uv;
        private readonly int[] frontIndices, backIndices;
        private readonly int cols, rows, count;
        private readonly float pageWidth, ratio;
        private int currentSide;

        public BookPageMesh(string name, Transform parent, Shader shader, int columns, int rowCount, float width, float aspect)
        {
            cols = Mathf.Max(1, columns); rows = Mathf.Max(1, rowCount);
            pageWidth = width; ratio = aspect; count = (cols + 1) * (rows + 1);
            Object = new GameObject(name); Object.transform.SetParent(parent, false);
            Mesh = new Mesh { name = name + " Mesh", indexFormat = count * 2 > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            Mesh.MarkDynamic();
            Object.AddComponent<MeshFilter>().sharedMesh = Mesh;
            renderer = Object.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            frontMaterial = CreateMaterial(shader, name + " Recto");
            backMaterial = CreateMaterial(shader, name + " Verso");
            renderer.sharedMaterials = new[] { frontMaterial, backMaterial };
            vertices = new Vector3[count * 2]; uv = new Vector2[count * 2];
            frontIndices = new int[cols * rows * 6]; backIndices = new int[frontIndices.Length];
            ConfigureSide(1);
            ApplyFlat(1, 0f);
        }

        private Material CreateMaterial(Shader shader, string name)
        {
            var m = new Material(shader) { name = name };
            m.SetColor("_Tint", Color.white);
            m.SetVector("_GridSize", new Vector4(cols, rows, 0, 0));
            m.SetFloat("_ShowGrid", 0f);
            m.SetFloat("_ShadeStrength", 0.38f);
            return m;
        }

        private void ConfigureSide(int side)
        {
            if (currentSide == side) return;
            currentSide = side;
            for (int j = 0; j <= rows; j++)
            {
                for (int i = 0; i <= cols; i++)
                {
                    int k = j * (cols + 1) + i;
                    float u = (float)i / cols, v = 1f - (float)j / rows;
                    uv[k] = new Vector2(side > 0 ? u : 1f - u, v);
                    uv[k + count] = new Vector2(side > 0 ? 1f - u : u, v);
                }
            }
            int t = 0;
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < cols; i++)
                {
                    int a = j * (cols + 1) + i, b = a + 1, d = a + cols + 1, c = d + 1;
                    AddTriangle(t, a, b, c, side); t += 3;
                    AddTriangle(t, a, c, d, side); t += 3;
                }
            }
            // Vertices must be assigned before indices when creating the mesh.
            Mesh.vertices = vertices; Mesh.uv = uv; Mesh.subMeshCount = 2;
            Mesh.SetTriangles(frontIndices, 0, false); Mesh.SetTriangles(backIndices, 1, false);
        }

        private void AddTriangle(int t, int a, int b, int c, int side)
        {
            if (side < 0) { int swap = b; b = c; c = swap; }
            frontIndices[t] = a; frontIndices[t + 1] = b; frontIndices[t + 2] = c;
            backIndices[t] = a + count; backIndices[t + 1] = c + count; backIndices[t + 2] = b + count;
        }

        public void SetTextures(Texture front, Texture back)
        {
            frontMaterial.mainTexture = front; backMaterial.mainTexture = back != null ? back : front;
        }

        public void SetGrid(bool visible, int gridColumns, int gridRows)
        {
            float state = visible ? 1f : 0f;
            var size = new Vector4(gridColumns, gridRows, 0, 0);
            frontMaterial.SetFloat("_ShowGrid", state); backMaterial.SetFloat("_ShowGrid", state);
            frontMaterial.SetVector("_GridSize", size); backMaterial.SetVector("_GridSize", size);
        }

        public void ApplyFlat(int side, float surfaceHeight)
        {
            Apply(side, surfaceHeight, new CurlGeometry.Parameters(true, 1, 0, 0, 1));
        }

        public void Apply(int side, float surfaceHeight, CurlGeometry.Parameters p)
        {
            ConfigureSide(side);
            for (int j = 0; j <= rows; j++)
            {
                double v = (double)j * ratio / rows;
                for (int i = 0; i <= cols; i++)
                {
                    double u = (double)i / cols;
                    var deformed = CurlGeometry.Deform(u, v, p);
                    var vertex = ToWorld(side, deformed, pageWidth, ratio, surfaceHeight);
                    int k = j * (cols + 1) + i;
                    vertices[k] = vertex; vertices[k + count] = vertex;
                }
            }
            Mesh.vertices = vertices;
            Mesh.RecalculateNormals();
            Mesh.RecalculateBounds();
        }

        public static Vector3 ToWorld(int side, CurlGeometry.Vertex vertex, float width, float heightRatio, float surfaceHeight)
        {
            return new Vector3((float)(side * vertex.U * width), surfaceHeight + (float)(vertex.Lift * width), (heightRatio * 0.5f - (float)vertex.V) * width);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Mesh);
            UnityEngine.Object.Destroy(frontMaterial); UnityEngine.Object.Destroy(backMaterial);
            UnityEngine.Object.Destroy(Object);
        }
    }
}
