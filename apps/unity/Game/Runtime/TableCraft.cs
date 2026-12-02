using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Catnight
{
    public sealed partial class TableView
    {
        private const float SeaWidth = 33f;
        private const float SeaDepth = 30f;
        private const float BoardZoom = 13.7f;
        private Mesh frameMesh;
        private Texture2D shoreline;
        private Texture2D tableBackdrop;
        private Material tableWater;
        private static readonly Color RimBrass = Palette.Hex("#AF844C");
        private static readonly Color DarkMetal = Palette.Hex("#5C432D");
        private static readonly Color Porcelain = Palette.Hex("#E8D5AA");

        private void CraftTable()
        {
            const int backdropSize = 96;
            const float backdropWidth = 180f;
            var backdrop = Shape(PrimitiveType.Cube, "Table backdrop", presentation, new Vector3(0, -1.40f, 0),
                new Vector3(backdropWidth, 1.45f, backdropWidth), Color.white);
            var matte = new Material(surfaceMaterial) { name = "Slate around the war table", color = Color.white };
            materials.Add("Table backdrop", matte);
            tableBackdrop = new Texture2D(backdropSize, backdropSize, TextureFormat.RGBA32, false)
                { name = "Table backdrop shading", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[backdropSize * backdropSize];
            Color center = Palette.Hex("#19363F"), edge = Palette.Hex("#12242B");
            for (int y = 0; y < backdropSize; y++)
                for (int x = 0; x < backdropSize; x++)
                {
                    var uv = new Vector2(x, y) / (backdropSize - 1f) - Vector2.one * .5f;
                    float fade = Mathf.SmoothStep(0, 1, uv.magnitude * backdropWidth / 44f);
                    pixels[y * backdropSize + x] = Color.Lerp(center, edge, fade);
                }
            tableBackdrop.SetPixels32(pixels);
            tableBackdrop.Apply(false, true);
            matte.SetTexture("_BaseMap", tableBackdrop);
            matte.SetFloat("_Smoothness", .12f);
            backdrop.GetComponent<MeshRenderer>().sharedMaterial = matte;
            var sea = Shape(PrimitiveType.Cylinder, "Water inlay", presentation, new Vector3(0, SeaLevel - .16f, 0),
                new Vector3(SeaWidth, .16f, SeaDepth), Palette.Sea);
            sea.GetComponent<MeshFilter>().sharedMesh = seaMesh = SmoothDisc(160);
            var waterShader = Resources.Load<Shader>("Rendering/BoardWater");
            if (waterShader != null)
            {
                tableWater = new Material(waterShader);
                materials.Add("Sea chart", tableWater);
                tableWater.SetColor("_Shallows", Palette.Hex("#378A8B"));
                tableWater.SetColor("_Deep", Palette.Hex("#102D45"));
                tableWater.SetColor("_Foam", Palette.Hex("#B0DBCC"));
                sea.GetComponent<MeshRenderer>().sharedMaterial = tableWater;
                sea.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var rim = new GameObject("Carved oak and brass frame", typeof(MeshFilter), typeof(MeshRenderer));
            rim.transform.SetParent(presentation, false);
            rim.GetComponent<MeshFilter>().sharedMesh = frameMesh = BuildFrame();
            rim.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                Grain("Carved oak grain", Palette.Hex("#BD8155"), new Vector2(6, 1.3f)),
                Material(RimBrass),
                Material(Palette.Hex("#452B20"))
            };
            for (int i = 0; i < 16; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2 / 16;
                Vector3 seat = new Vector3(Mathf.Cos(angle) * SeaWidth * .522f, SeaLevel + .11f, Mathf.Sin(angle) * SeaDepth * .522f);
                Disc("Frame pin", presentation, seat, .15f, .034f, DarkMetal);
                Disc("Brass rivet", presentation, seat + Vector3.up * .025f, .105f, .024f, RimBrass);
            }
        }

        private Material Grain(string name, Color tint, Vector2 repeat)
        {
            var grain = new Material(surfaceMaterial) { color = tint };
            grain.SetTexture("_BaseMap", Resources.Load<Texture2D>("Generated/Textures/oak-tile"));
            grain.SetTextureScale("_BaseMap", repeat);
            grain.SetFloat("_Smoothness", .29f);
            materials.Add(name, grain);
            return grain;
        }

        private static Mesh BuildFrame()
        {
            const int segments = 160;
            // A raised inner lip, two brass strings, then the rounded outer apron.
            (float radius, float height, int material)[] profile =
            {
                (1.000f, -.02f, 2), (1.004f, .055f, 1), (1.012f, .075f, 0),
                (1.028f, .110f, 1), (1.033f, .110f, 0), (1.055f, .091f, 1),
                (1.061f, .079f, 0), (1.073f, .019f, 2), (1.078f, -.255f, 0),
                (1.071f, -.365f, 0)
            };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int band = 0; band < profile.Length - 1; band++)
            {
                var inside = profile[band];
                var outside = profile[band + 1];
                var faces = indices[inside.material];
                int start = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float u = i / (float)segments;
                    float angle = u * Mathf.PI * 2;
                    float x = Mathf.Cos(angle) * SeaWidth * .5f;
                    float z = Mathf.Sin(angle) * SeaDepth * .5f;
                    vertices.Add(new Vector3(x * inside.radius, SeaLevel + inside.height, z * inside.radius));
                    vertices.Add(new Vector3(x * outside.radius, SeaLevel + outside.height, z * outside.radius));
                    uv.Add(new Vector2(u, (inside.radius - 1) * 18));
                    uv.Add(new Vector2(u, (outside.radius - 1) * 18));
                    if (i == 0) continue;
                    int previous = start + (i - 1) * 2;
                    faces.Add(previous); faces.Add(previous + 2); faces.Add(previous + 3);
                    faces.Add(previous); faces.Add(previous + 3); faces.Add(previous + 1);
                }
            }
            var mesh = new Mesh { name = "Moulded war table frame", subMeshCount = indices.Length };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateNormals();
            return mesh;
        }

        private GameObject Disc(string name, Transform parent, Vector3 at, float diameter, float thickness, Color tint)
        {
            var disc = new GameObject(name, typeof(MeshRenderer), typeof(MeshFilter));
            disc.transform.SetParent(parent, false);
            disc.transform.localPosition = at;
            disc.transform.localScale = new Vector3(diameter, thickness * .5f, diameter);
            disc.GetComponent<MeshFilter>().sharedMesh = seaMesh;
            disc.GetComponent<MeshRenderer>().sharedMaterial = Material(tint);
            return disc;
        }

        private void PaintShallows(JArray hexes)
        {
            if (tableWater == null) return;
            const int width = 176, height = 160;
            var centers = new Vector3[hexes.Count];
            for (int i = 0; i < centers.Length; i++) centers[i] = HexCenter((int)hexes[i]["q"], (int)hexes[i]["r"]);
            var pixels = new Color32[width * height];
            float apothem = Radius * Mathf.Sqrt(3) * .5f;
            for (int row = 0; row < height; row++)
                for (int column = 0; column < width; column++)
                {
                    float x = ((column + .5f) / width - .5f) * SeaWidth;
                    float z = ((row + .5f) / height - .5f) * SeaDepth;
                    float closest = float.PositiveInfinity;
                    foreach (var center in centers)
                    {
                        float dx = Mathf.Abs(x - center.x), dz = Mathf.Abs(z - center.z);
                        closest = Mathf.Min(closest, Mathf.Max(dx, dx * .5f + dz * .8660254f) - apothem * .995f);
                    }
                    byte depth = (byte)Mathf.RoundToInt(Mathf.Clamp01(closest / 5f) * 255);
                    pixels[row * width + column] = new Color32(depth, 0, 0, 255);
                }
            if (shoreline == null)
            {
                shoreline = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
                { name = "Table shoreline distance", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tableWater.SetTexture("_Shore", shoreline);
            }
            shoreline.SetPixels32(pixels);
            shoreline.Apply(false, false);
        }
    }
}
