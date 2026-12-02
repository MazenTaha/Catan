using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Catnight
{
    public sealed partial class TableView : MonoBehaviour
    {
        public Action<JToken> Picked;
        private Transform terrainRoot, pieceRoot, targetRoot;
        private Transform presentation;
        private Camera tableCamera;
        private Font font, numeralFont;
        private Material surfaceMaterial;
        private Mesh seaMesh, tilesMesh;
        private readonly Dictionary<Collider, (JToken action, Renderer face)> targets =
            new Dictionary<Collider, (JToken, Renderer)>();
        private Collider hoveredTarget;
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private float yaw = 0, pitch = 53, distance = 37;
        private const float Radius = 2.7f;
        private const float SeaLevel = -.30f;
        internal const float ViewLeft = .018f;
        internal const float ViewRight = .735f;
        internal const float ViewBottom = .155f;
        internal const float ViewTop = .835f;

        public void Initialize()
        {
            font = Resources.Load<Font>("Generated/Fonts/IMFellDWPica-Regular");
            numeralFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            surfaceMaterial = Resources.Load<Material>("TableSurface");
            if (surfaceMaterial == null) throw new InvalidOperationException("Missing TableSurface. Run Catnight > Create playable table in the Editor.");
            presentation = new GameObject("War table presentation").transform;
            presentation.SetParent(transform, false);
            terrainRoot = new GameObject("Island").transform;
            terrainRoot.SetParent(presentation, false);
            pieceRoot = new GameObject("Player pieces").transform;
            pieceRoot.SetParent(presentation, false);
            targetRoot = new GameObject("Legal targets").transform;
            targetRoot.SetParent(presentation, false);
            tableCamera = Camera.main;
            if (tableCamera == null) tableCamera = new GameObject("Table camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            tableCamera.transform.SetParent(presentation, false);
            tableCamera.tag = "MainCamera";
            tableCamera.clearFlags = CameraClearFlags.SolidColor;
            tableCamera.backgroundColor = Palette.Hex("#10252C");
            tableCamera.allowMSAA = true;
            tableCamera.orthographic = true;
            tableCamera.orthographicSize = BoardZoom;
            tableCamera.nearClipPlane = .1f;
            tableCamera.farClipPlane = 120;
            tableCamera.rect = new Rect(ViewLeft, ViewBottom, ViewRight - ViewLeft, ViewTop - ViewBottom);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#B8C9E0");
            RenderSettings.ambientEquatorColor = Palette.Hex("#A39A92");
            RenderSettings.ambientGroundColor = Palette.Hex("#6D5540");
            var light = new GameObject("War table key light", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(presentation, false);
            light.type = LightType.Directional;
            light.color = Palette.Hex("#FFEAD0");
            light.intensity = 1.22f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(43, -40, 0);
            CraftTable();
            PositionCamera();
        }

        public void Show(bool visible) => presentation.gameObject.SetActive(visible);

        private void PositionCamera()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            tableCamera.transform.position = rotation * new Vector3(0, 0, -distance);
            tableCamera.transform.rotation = rotation;
        }

        private void Update()
        {
            if (tableCamera == null || !tableCamera.isActiveAndEnabled || Mouse.current == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                Highlight(null);
                return;
            }
            var mouse = Mouse.current;
            if (!tableCamera.pixelRect.Contains(mouse.position.ReadValue()))
            {
                Highlight(null);
                return;
            }
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * .16f;
                pitch = Mathf.Clamp(pitch - delta.y * .12f, 30, 75);
                PositionCamera();
            }
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0) tableCamera.orthographicSize = Mathf.Clamp(tableCamera.orthographicSize - scroll * .008f, 7, 16);
            Collider selected = PickTarget(mouse.position.ReadValue());
            Highlight(selected);
            if (selected != null && mouse.leftButton.wasPressedThisFrame) Picked?.Invoke(targets[selected].action);
        }

        public static Vector3 Vertex(string id, float height = .48f)
        {
            var values = id.Split(',');
            return new Vector3(int.Parse(values[0]) * Mathf.Sqrt(3) * .5f * Radius, height, -int.Parse(values[1]) * .5f * Radius);
        }

        private Material Material(Color color)
        {
            string key = ColorUtility.ToHtmlStringRGBA(color);
            if (materials.TryGetValue(key, out var existing)) return existing;
            var material = new Material(surfaceMaterial);
            material.color = color;
            material.SetFloat("_Smoothness", .22f);
            materials.Add(key, material);
            return material;
        }

        private GameObject Shape(PrimitiveType type, string label, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = label;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = Material(color);
            var collider = item.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            return item;
        }

        /// <summary>A many-sided cylinder in the primitive's object space (radius .5, y from -1 to 1).</summary>
        private static Mesh SmoothDisc(int sides)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            vertices.Add(Vector3.up);
            normals.Add(Vector3.up);
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                var rim = new Vector3(Mathf.Cos(angle) * .5f, 0, Mathf.Sin(angle) * .5f);
                vertices.Add(rim + Vector3.up); normals.Add(Vector3.up);
                vertices.Add(rim + Vector3.up); normals.Add(rim.normalized);
                vertices.Add(rim + Vector3.down); normals.Add(rim.normalized);
                if (i == 0) continue;
                int top = 1 + i * 3, previous = top - 3;
                triangles.AddRange(new[] { 0, top, previous });
                triangles.AddRange(new[] { previous + 1, top + 1, top + 2, previous + 1, top + 2, previous + 2 });
            }
            var mesh = new Mesh { name = "Sea disc" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Clear(Transform root)
        {
            foreach (Transform child in root) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        }

        // ---------------------------------------------------------------- the island
        // Ported from the Unreal table (CatnightBoardActor): sand shelves under bevelled terrain slabs,
        // original Blender scenery per terrain, ivory tokens with odds pips, timber harbour landings.
        private const float TileTop = .15f;
        private readonly BoardArt art = new BoardArt();

        private struct Dress
        {
            public string Family, Name; public float Size; public bool Footprint; public int Min, Max;
            public Dress(string family, string name, float size, bool footprint, int min, int max)
            { Family = family; Name = name; Size = size; Footprint = footprint; Min = min; Max = max; }
        }

        private static Dress[] DressFor(string terrain)
        {
            switch (terrain)
            {
                case "witchwood": return new[] {
                    new Dress("flora", "Spruce", .46f, false, 2, 3), new Dress("flora", "Oak", .40f, false, 1, 2),
                    new Dress("flora", "OakB", .38f, false, 1, 2), new Dress("flora", "Lime", .36f, false, 1, 1),
                    new Dress("flora", "Fir", .42f, false, 1, 2), new Dress("flora", "Sapling", .18f, false, 2, 3),
                    new Dress("flora", "ShrubA", .09f, false, 2, 4), new Dress("flora", "ShrubB", .09f, false, 2, 3),
                    new Dress("props", "LogPile", .16f, true, 0, 1), new Dress("props", "MushRed", .03f, false, 1, 2) };
                case "fields": return new[] {
                    new Dress("flora", "WheatA", .12f, false, 10, 13), new Dress("flora", "WheatB", .12f, false, 10, 13),
                    new Dress("flora", "WheatC", .12f, false, 9, 12), new Dress("flora", "Stook", .1f, false, 1, 3),
                    new Dress("village", "Mill", .48f, false, 0, 1), new Dress("village", "HayBale", .05f, false, 1, 2) };
                case "moors": return new[] {
                    new Dress("flora", "GrassA", .06f, false, 8, 11), new Dress("flora", "GrassB", .06f, false, 7, 10),
                    new Dress("flora", "Daisy", .03f, false, 3, 5), new Dress("flora", "Buttercup", .03f, false, 2, 4),
                    new Dress("flora", "Poppy", .03f, false, 1, 3), new Dress("village", "Sheep", .08f, false, 3, 5),
                    new Dress("village", "Barn", .30f, true, 0, 1), new Dress("flora", "Lime", .34f, false, 0, 1) };
                case "ashen": return new[] {
                    new Dress("rocks", "ClayA", .34f, true, 1, 2), new Dress("rocks", "ClayB", .30f, true, 1, 2),
                    new Dress("village", "Kiln", .16f, false, 1, 1), new Dress("props", "BrickStack", .06f, false, 1, 2),
                    new Dress("flora", "ShrubA", .08f, false, 1, 3), new Dress("flora", "GrassB", .04f, false, 3, 5) };
                case "peaks": return new[] {
                    new Dress("rocks", "CragA", .62f, false, 1, 1), new Dress("rocks", "CragB", .52f, false, 1, 1),
                    new Dress("rocks", "CragC", .46f, false, 0, 1), new Dress("rocks", "BoulderA", .10f, false, 1, 2),
                    new Dress("rocks", "BoulderB", .09f, false, 1, 2), new Dress("rocks", "BoulderC", .08f, false, 1, 2),
                    new Dress("village", "Mine", .18f, false, 0, 1), new Dress("flora", "Fir", .30f, false, 0, 2) };
                default: return new[] {
                    new Dress("props", "Ruin", .34f, true, 1, 1), new Dress("props", "DesertStones", .06f, false, 2, 3),
                    new Dress("flora", "DryScrub", .06f, false, 3, 5), new Dress("props", "SandRidge", .28f, true, 1, 2) };
            }
        }

        private static Color TerrainTop(string terrain)
        {
            switch (terrain)
            {
                case "witchwood": return Rgb(61, 107, 70);
                case "ashen": return Rgb(169, 101, 70);
                case "moors": return Rgb(128, 159, 83);
                case "fields": return Rgb(204, 159, 63);
                case "peaks": return Rgb(122, 131, 147);
                default: return Rgb(216, 185, 133);
            }
        }

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        public static Vector3 HexCenter(int q, int r, float height = TileTop) => new Vector3(Mathf.Sqrt(3) * Radius * (q + .5f * r), height, -1.5f * Radius * r);

        private static Vector3[] Corners(Vector3 center)
        {
            var corners = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float angle = (90 + 60 * i) * Mathf.Deg2Rad;
                corners[i] = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Radius;
            }
            return corners;
        }

        private static bool HasToken(JToken token) => token != null && token.Type != JTokenType.Null;
        private static int Pips(JToken token) => HasToken(token) ? 6 - Mathf.Abs(7 - (int)token) : 0;

        private static int SeedOf(string seed)
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char c in seed) hash = (hash ^ c) * 16777619;
                return hash;
            }
        }

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void Tiles(JArray hexes, int seed)
        {
            const int rimPoints = 24;
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var textureWeights = new List<Vector4>();
            var triangles = new List<int>();
            void Point(Vector3 point, Color color, Vector4 weights)
            {
                triangles.Add(vertices.Count);
                vertices.Add(point);
                color.a = 1;
                colors.Add(color.linear);
                textureWeights.Add(weights);
            }
            var sand = new Vector4(0, 0, 0, 1);
            var bedrock = new Vector4(0, 0, .72f, .28f);
            foreach (JObject hex in hexes)
            {
                var random = new System.Random(seed + (int)hex["id"] * 7919);
                float offset = Range(random, 0, 80);
                var center = HexCenter((int)hex["q"], (int)hex["r"]);
                var corners = Corners(center);
                string terrain = (string)hex["terrain"];
                Color pigment = TerrainTop(terrain);
                Vector4 layer = terrain switch
                {
                    "peaks" => new Vector4(.14f, 0, .86f, 0),
                    "ashen" => new Vector4(.12f, .88f, 0, 0),
                    "fields" => new Vector4(.29f, .42f, 0, .29f),
                    "waste" => sand,
                    _ => new Vector4(1, 0, 0, 0)
                };
                (float scale, float height, Color color, Vector4 texture)[] profile =
                {
                    (0, TileTop, pigment, layer), (.32f, TileTop, pigment, layer),
                    (.65f, TileTop + .012f, pigment, layer), (.952f, TileTop - .015f, pigment * .91f, layer),
                    (.990f, .032f, Color.Lerp(pigment, Rgb(205,171,119), .62f), sand),
                    (.996f, -.11f, Rgb(174,143,104), bedrock), (.996f, -.48f, Rgb(115,91,70), bedrock)
                };
                Vector3 OnRing(int ring, int point)
                {
                    var band = profile[ring];
                    int side = (point / 4) % 6;
                    var edge = Vector3.Lerp(corners[side], corners[(side + 1) % 6], point % 4 / 4f);
                    var position = center + (edge - center) * band.scale;
                    position.y = band.height;
                    return position;
                }
                void Coat(int ring, Vector3 position)
                {
                    var band = profile[ring];
                    float wash = .89f + .24f * Mathf.PerlinNoise(position.x * .71f + offset, position.z * .70f + offset);
                    if (terrain == "fields" && ring <= 3)
                        wash *= .96f + .06f * Mathf.Sin((position.x - center.x + .34f * (position.z - center.z)) * 9);
                    Point(position, band.color * wash, band.texture);
                }
                for (int ring = 0; ring < profile.Length - 1; ring++)
                for (int i = 0; i < rimPoints; i++)
                {
                    var a = OnRing(ring, i);
                    var b = OnRing(ring, i + 1);
                    var c = OnRing(ring + 1, i + 1);
                    var d = OnRing(ring + 1, i);
                    Coat(ring, a); Coat(ring + 1, c); Coat(ring + 1, d);
                    if (ring == 0) continue;
                    Coat(ring, a); Coat(ring, b); Coat(ring + 1, c);
                }
            }
            if (tilesMesh != null) Destroy(tilesMesh);
            var mesh = tilesMesh = new Mesh { name = "Island tiles", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(1, textureWeights);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var item = new GameObject("Island tiles", typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(terrainRoot, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (!materials.TryGetValue("Painted tiles", out var material))
            {
                var shader = Shader.Find("Catnight/Coast Vertex");
                material = shader != null ? new Material(shader) : new Material(surfaceMaterial);
                Palette.AddGroundDetail(material);
                materials.Add("Painted tiles", material);
            }
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void Scenery(JObject hex, int seed)
        {
            var random = new System.Random(seed ^ ((int)hex["id"] * 104729 + 17));
            var center = HexCenter((int)hex["q"], (int)hex["r"]);
            var corners = Corners(center);
            var taken = new List<(Vector3 at, float radius)>();
            float clear = (HasToken(hex["token"]) ? .36f : .22f) * Radius;
            foreach (var dress in DressFor((string)hex["terrain"]))
            {
                if (!art.Has(dress.Family, dress.Name)) continue;
                int count = random.Next(dress.Min, dress.Max + 1);
                float footprint = (dress.Footprint ? .5f : .28f) * dress.Size * Radius;
                for (int k = 0; k < count; k++)
                    for (int attempt = 0; attempt < 24; attempt++)
                    {
                        float angle = Range(random, 0, 2 * Mathf.PI);
                        float distance = Mathf.Sqrt((float)random.NextDouble()) * .76f * Radius;
                        var p = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                        if (Flat(p - center) < clear + footprint) continue;
                        bool free = true;
                        foreach (var corner in corners) if (Flat(p - corner) < .26f * Radius + footprint) { free = false; break; }
                        if (free) foreach (var other in taken) if (Flat(p - other.at) < (other.radius + footprint) * .9f) { free = false; break; }
                        if (!free) continue;
                        taken.Add((p, footprint));
                        art.Place(dress.Family, dress.Name, terrainRoot, p, Range(random, 0, 360), dress.Size * Radius * Range(random, .85f, 1.15f), dress.Footprint);
                        break;
                    }
            }
        }

        private TextMesh Label(string value, Transform parent, Vector3 position, float size, Color color, bool number = false)
        {
            var text = new GameObject("Label " + value).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = position;
            text.transform.localRotation = Quaternion.Euler(90, 0, 0);
            text.text = value;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 72;
            text.characterSize = size / 7.2f;
            text.color = color;
            Font type = number ? numeralFont : font;
            if (type != null) { text.font = type; text.GetComponent<Renderer>().sharedMaterial = type.material; }
            if (number) text.fontStyle = FontStyle.Bold;
            return text;
        }

        private void Token(JToken value, Vector3 center)
        {
            bool red = (int)value == 6 || (int)value == 8;
            Color ink = red ? Palette.Hex("#9E302C") : Palette.Hex("#272520");
            var c = center + Vector3.up * .025f * Radius;
            Disc("Number token foot", terrainRoot, c, .486f * Radius, .054f * Radius, DarkMetal);
            Disc("Number token brass bezel", terrainRoot, c + Vector3.up * .024f * Radius, .466f * Radius, .024f * Radius, RimBrass);
            float face = .413f * Radius;
            Disc("Ivory number token", terrainRoot, c + Vector3.up * .039f * Radius, face, .023f * Radius, Porcelain);
            Label((string)value, terrainRoot, c + new Vector3(0, .058f * Radius, .031f * Radius), .225f * Radius, ink, true);
            int count = Pips(value);
            for (int k = 0; k < count; k++)
            {
                float x = (k - (count - 1) * .5f) * .055f * Radius;
                Disc("Odds pip", terrainRoot, c + new Vector3(x, .054f * Radius, -.127f * Radius), .028f * Radius, .006f * Radius, ink);
            }
        }

        private static string ResourceName(string key)
        {
            switch (key) { case "wood": return "Lumber"; case "clay": return "Brick"; case "wool": return "Wool"; case "grain": return "Grain"; case "ore": return "Ore"; default: return ""; }
        }

        private void Harbor(JObject harbor, JArray hexes)
        {
            var ends = (JArray)harbor["vertices"];
            Vector3 a = Vertex((string)ends[0], TileTop), b = Vertex((string)ends[1], TileTop);
            var tile = (JObject)hexes[(int)harbor["hex"]];
            int id = (int)harbor["id"];
            var root = new GameObject("Harbour " + id).transform;
            root.SetParent(terrainRoot, false);
            var middle = (a + b) * .5f;
            var outward = (middle - HexCenter((int)tile["q"], (int)tile["r"])).normalized;
            var side = Vector3.Cross(Vector3.up, outward);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            Vector3 At(float alongShore, float offshore, float height) =>
                middle + (side * alongShore + outward * offshore) * Radius + Vector3.up * (height - TileTop);

            // Leave both settlement spots open. Each approach starts just inside its corner and seats under the landing.
            HarborDeck(root, "Shore bridge 1", At(-.42f, -.12f, TileTop), At(-.12f, .48f, .065f), .17f);
            HarborDeck(root, "Shore bridge 2", At(.42f, -.12f, TileTop), At(.12f, .48f, .065f), .17f);
            HarborDeck(root, "Shared landing", At(0, .405f, .095f), At(0, .69f, .095f), .44f);
            HarborDeck(root, "Ship pier", At(0, .66f, .065f), At(0, .956f, .015f), .21f);

            int berth = (id % 2 == 0) ? 1 : -1;
            var random = new System.Random((int)harbor["hex"] * 31 + id);
            string[] boats = { "Boat", "BoatSloop", "BoatStriped" };
            // The Blender hull's keel is about one tenth of the hull length below its waterline.
            var ship = art.Place("village", boats[random.Next(3)], root, At(berth * .24f, .91f, SeaLevel - .04f * Radius),
                yaw, .42f * Radius, true);
            if (ship != null)
            {
                Vector3 start = At(berth * .061f, .87f, .061f);
                Vector3 end = At(berth * .206f, .845f, SeaLevel + .032f * Radius);
                Vector3 span = end - start;
                var gangway = Shape(PrimitiveType.Cube, "Boarding gangway", root, (start + end) * .5f,
                    new Vector3(.083f * Radius, .019f * Radius, span.magnitude), Rgb(177, 137, 84));
                gangway.transform.localRotation = Quaternion.LookRotation(span);
            }

            var plaque = At(0, .548f, .095f + .023f * Radius);
            Disc("Harbour bezel", root, plaque, .351f * Radius, .028f * Radius, DarkMetal);
            Disc("Harbour plaque", root, plaque + Vector3.up * .014f * Radius, .324f * Radius, .019f * Radius, Porcelain);
            string kind = (string)harbor["kind"];
            bool any = string.IsNullOrEmpty(kind) || kind == "any";
            var engraving = plaque + Vector3.up * .029f * Radius;
            Color rateInk = Palette.Hex("#493124");
            Label(any ? "3:1" : "2:1", root, engraving + Vector3.forward * (any ? 0 : .052f * Radius),
                .119f * Radius, rateInk, true);
            if (!any)
                Label(ResourceName(kind), root, engraving - Vector3.forward * .057f * Radius, .073f * Radius, rateInk, true);
        }

        private void HarborDeck(Transform harbour, string name, Vector3 start, Vector3 end, float width)
        {
            var deck = new GameObject(name).transform;
            deck.SetParent(harbour, false);
            Vector3 direction = end - start;
            float length = direction.magnitude;
            width *= Radius;
            Quaternion rotation = Quaternion.LookRotation(direction);
            Vector3 side = rotation * Vector3.right;
            Color timber = Rgb(125, 86, 48), pale = Rgb(177, 137, 84);
            var beam = Shape(PrimitiveType.Cube, "Underframe", deck, (start + end) * .5f - Vector3.up * (.03f * Radius),
                new Vector3(width * .87f, .036f * Radius, length), timber);
            beam.transform.localRotation = rotation;

            int boards = Mathf.CeilToInt(length / (.057f * Radius));
            for (int i = 0; i < boards; i++)
            {
                Vector3 center = Vector3.Lerp(start, end, (i + .5f) / boards);
                var plank = Shape(PrimitiveType.Cube, "Plank", deck, center,
                    new Vector3(width, .026f * Radius, length / boards * .92f), i % 3 == 0 ? pale : Rgb(152, 109, 65));
                plank.transform.localRotation = rotation;
            }

            int pilePairs = Mathf.Max(1, Mathf.FloorToInt(length / (.31f * Radius)));
            float baseHeight = SeaLevel - .12f * Radius;
            for (int index = 1; index <= pilePairs; index++)
            {
                Vector3 center = Vector3.Lerp(start, end, index / (pilePairs + 1f));
                foreach (int sign in new[] { -1, 1 })
                {
                    Vector3 top = center + side * (sign * width * .42f) + Vector3.up * (.048f * Radius);
                    float height = top.y - baseHeight;
                    Shape(PrimitiveType.Cylinder, "Pile", deck, top - Vector3.up * (height * .5f),
                        new Vector3(.037f * Radius, height * .5f, .037f * Radius), timber);
                }
            }
        }

        public void Build(JObject state)
        {
            Clear(terrainRoot);
            var hexes = (JArray)state["board"]["hexes"];
            int seed = SeedOf((string)state["config"]["seed"]);
            PaintShallows(hexes);
            Tiles(hexes, seed);
            foreach (JObject hex in hexes)
            {
                Scenery(hex, seed);
                if (HasToken(hex["token"])) Token(hex["token"], HexCenter((int)hex["q"], (int)hex["r"]));
            }
            foreach (JObject harbor in (JArray)state["board"]["harbors"]) Harbor(harbor, hexes);
            Refresh(state);
        }

        public void Refresh(JObject state)
        {
            Clear(pieceRoot);
            var hexes = (JArray)state["board"]["hexes"];
            var players = (JArray)state["players"];
            Color ink = Rgb(28, 24, 20);
            foreach (var road in ((JObject)state["causeways"]).Properties())
            {
                var ends = road.Name.Split('|');
                Vector3 a = Vertex(ends[0], TileTop), b = Vertex(ends[1], TileTop);
                Vector3 direction = b - a;
                var rotation = Quaternion.LookRotation(direction);
                float length = Vector3.Distance(a, b) - .06f * Radius;
                Color owner = Palette.Player((string)players[(int)road.Value]["color"]);
                Vector3 center = (a + b) * .5f;
                Shape(PrimitiveType.Cube, "Road footing", pieceRoot, center + Vector3.up * .004f * Radius,
                    new Vector3(.174f * Radius, .042f * Radius, length), ink).transform.localRotation = rotation;
                Shape(PrimitiveType.Cube, "Road player inlay", pieceRoot, center + Vector3.up * .024f * Radius,
                    new Vector3(.149f * Radius, .026f * Radius, length * .985f), owner).transform.localRotation = rotation;
                float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg - 90;
                var model = art.Place("village", "Road", pieceRoot, center + Vector3.up * .036f * Radius, yaw, length * .97f, true);
                BoardArt.PaintOwner(model, owner);
            }
            foreach (var building in ((JObject)state["buildings"]).Properties())
            {
                var p = Vertex(building.Name, TileTop);
                int owner = (int)building.Value["owner"];
                Color color = Palette.Player((string)players[owner]["color"]);
                bool city = (string)building.Value["kind"] == "citadel";
                // Face the strongest producing neighbour.
                Vector3 toward = Vector3.forward;
                int best = -1;
                foreach (JObject hex in hexes)
                {
                    var c = HexCenter((int)hex["q"], (int)hex["r"]);
                    if (Flat(c - p) > Radius * 1.05f) continue;
                    int pips = Pips(hex["token"]);
                    if (pips > best) { best = pips; toward = c - p; }
                }
                float disc = (city ? .22f : .17f) * Radius;
                Disc("Building seal rim", pieceRoot, p + Vector3.up * .005f * Radius, 2.16f * disc, .038f * Radius, DarkMetal);
                Disc("Owner seal", pieceRoot, p + Vector3.up * .017f * Radius, 1.93f * disc, .017f * Radius, color);
                float yaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
                var model = art.Place("village", city ? "Hall" : "Cottage", pieceRoot, p + Vector3.up * .025f * Radius, yaw, (city ? .4f : .3f) * Radius, true);
                if (model != null) BoardArt.PaintOwner(model, color);
                else Shape(PrimitiveType.Cube, city ? "City" : "Settlement", pieceRoot, p + Vector3.up * .12f * Radius, Vector3.one * disc * 1.4f, color);
            }
            if (state["wraithHex"] != null && state["wraithHex"].Type != JTokenType.Null)
            {
                var tile = (JObject)hexes[(int)state["wraithHex"]];
                var p = HexCenter((int)tile["q"], (int)tile["r"]) + (HasToken(tile["token"]) ? new Vector3(.5f * Radius, 0, 0) : Vector3.zero);
                if (art.Place("village", "Robber", pieceRoot, p, 180, .42f * Radius, false) == null)
                    Shape(PrimitiveType.Cylinder, "Robber", pieceRoot, p + Vector3.up * .2f * Radius, new Vector3(.2f * Radius, .2f * Radius, .2f * Radius), ink);
            }
        }

        public void ShowTargets(IEnumerable<JToken> actions)
        {
            targets.Clear();
            hoveredTarget = null;
            Clear(targetRoot);
            foreach (JToken action in actions)
            {
                Vector3 position, size = new Vector3(.36f, .055f, .36f);
                Quaternion angle = Quaternion.Euler(0, 45, 0);
                if (action["vertex"] != null) position = Vertex((string)action["vertex"], .29f);
                else if (action["edge"] != null)
                {
                    string[] ends = ((string)action["edge"]).Split('|');
                    Vector3 from = Vertex(ends[0], .29f), to = Vertex(ends[1], .29f);
                    position = (from + to) * .5f;
                    angle = Quaternion.LookRotation(to - from);
                    size = new Vector3(.24f, .055f, .64f);
                }
                else if (action["hex"] != null)
                {
                    int hex = (int)action["hex"];
                    var state = GetComponent<CatnightApp>().Match.State;
                    var tile = (JObject)state["board"]["hexes"][hex];
                    position = HexCenter((int)tile["q"], (int)tile["r"], .35f) + Vector3.right * .70f;
                }
                else continue;
                var marker = new GameObject("Legal board target", typeof(BoxCollider));
                marker.transform.SetParent(targetRoot, false);
                marker.transform.SetLocalPositionAndRotation(position, angle);
                Shape(PrimitiveType.Cube, "Marker rim", marker.transform, Vector3.zero, size, DarkMetal);
                var face = Shape(PrimitiveType.Cube, "Marker inlay", marker.transform, Vector3.up * .038f,
                    new Vector3(size.x * .77f, .038f, size.z * .82f), RimBrass).GetComponent<Renderer>();
                var collider = marker.GetComponent<BoxCollider>();
                collider.size = new Vector3(size.x + .14f, .22f, size.z + .14f);
                targets.Add(collider, (action, face));
            }
        }

        private Collider PickTarget(Vector2 screen)
        {
            if (targets.Count == 0 || !tableCamera.pixelRect.Contains(screen)) return null;
            return Physics.Raycast(tableCamera.ScreenPointToRay(screen), out var hit, 120) && targets.ContainsKey(hit.collider)
                ? hit.collider : null;
        }

        private void Highlight(Collider selected)
        {
            if (selected == hoveredTarget) return;
            if (hoveredTarget != null && targets.TryGetValue(hoveredTarget, out var previous))
                previous.face.sharedMaterial = Material(RimBrass);
            hoveredTarget = selected;
            if (selected != null) targets[selected].face.sharedMaterial = Material(Palette.Brass);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal int VerifyTargetPicking()
        {
            float beforeYaw = yaw, beforePitch = pitch;
            int hits = 0;
            try
            {
                Physics.SyncTransforms();
                foreach (float heading in new[] { 0f, -28f, 31f })
                {
                    yaw = heading;
                    pitch = heading < 0 ? 62 : 53;
                    PositionCamera();
                    foreach (var target in targets.Keys)
                    {
                        Vector3 screen = tableCamera.WorldToScreenPoint(target.bounds.center);
                        if (PickTarget(screen) != target)
                            throw new InvalidOperationException("A visible placement marker could not be picked at " + heading + " degrees.");
                        hits++;
                    }
                }
            }
            finally
            {
                yaw = beforeYaw;
                pitch = beforePitch;
                PositionCamera();
            }
            return hits;
        }
#endif

        private void OnDestroy()
        {
            if (seaMesh != null) Destroy(seaMesh);
            if (frameMesh != null) Destroy(frameMesh);
            if (shoreline != null) Destroy(shoreline);
            if (tableBackdrop != null) Destroy(tableBackdrop);
            if (tilesMesh != null) Destroy(tilesMesh);
            foreach (var material in materials.Values) Destroy(material);
        }
    }
}
