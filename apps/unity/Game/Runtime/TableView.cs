using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Catnight
{
    public sealed class TableView : MonoBehaviour
    {
        public Action<JToken> Picked;
        private Transform terrainRoot, pieceRoot, targetRoot;
        private Transform presentation;
        private Camera tableCamera;
        private Font font;
        private Material surfaceMaterial;
        private Mesh seaMesh, tilesMesh;
        private readonly Dictionary<Collider, JToken> targets = new Dictionary<Collider, JToken>();
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private float yaw = 0, pitch = 48, distance = 32;
        private const float Radius = 2.7f;

        public void Initialize()
        {
            font = Resources.Load<Font>("Generated/Fonts/IMFellDWPica-Regular");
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
            tableCamera.backgroundColor = Palette.Oak;
            tableCamera.orthographic = true;
            tableCamera.orthographicSize = 11;
            tableCamera.nearClipPlane = .1f;
            tableCamera.farClipPlane = 120;
            tableCamera.rect = new Rect(.18f, .04f, .64f, .92f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#B1CDD9");
            RenderSettings.ambientEquatorColor = Palette.Hex("#A7A998");
            RenderSettings.ambientGroundColor = Palette.Hex("#645849");
            var light = new GameObject("Warm afternoon", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(presentation, false);
            light.type = LightType.Directional;
            light.color = Palette.Hex("#FFE4B4");
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48, -35, 0);
            Shape(PrimitiveType.Cube, "Oak table", presentation, new Vector3(0, -1.3f, 0), new Vector3(35, 1.3f, 29), Palette.Hex("#493C2B"));
            var sea = Shape(PrimitiveType.Cylinder, "Sea chart", presentation, new Vector3(0, -.46f, 0), new Vector3(30, .16f, 25), Palette.Sea);
            sea.GetComponent<MeshFilter>().sharedMesh = seaMesh = SmoothDisc(128);
            var waterShader = Resources.Load<Shader>("Rendering/BoardWater");
            if (waterShader != null)
            {
                var water = new Material(waterShader);
                materials.Add("Sea chart", water);
                sea.GetComponent<Renderer>().sharedMaterial = water;
            }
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
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            var mouse = Mouse.current;
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * .16f;
                pitch = Mathf.Clamp(pitch - delta.y * .12f, 30, 75);
                PositionCamera();
            }
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0) tableCamera.orthographicSize = Mathf.Clamp(tableCamera.orthographicSize - scroll * .008f, 7, 14);
            if (mouse.leftButton.wasPressedThisFrame && Physics.Raycast(tableCamera.ScreenPointToRay(mouse.position.ReadValue()), out var hit, 120))
            {
                if (targets.TryGetValue(hit.collider, out var action)) Picked?.Invoke(action);
            }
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
                case "witchwood": return Rgb(52, 98, 44);
                case "ashen": return Rgb(176, 98, 62);
                case "moors": return Rgb(118, 172, 72);
                case "fields": return Rgb(214, 178, 82);
                case "peaks": return Rgb(120, 124, 128);
                default: return Rgb(222, 196, 140);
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
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                var linear = color.linear; // vertex colours are not converted from sRGB like material colours
                colors.Add(linear); colors.Add(linear); colors.Add(linear);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            void Prism(Vector3 center, Vector3[] ring, float top, float bottom, Color topColor, Color side, System.Random random, float vary)
            {
                var c = new Vector3(center.x, top, center.z);
                for (int k = 0; k < ring.Length; k++)
                {
                    var a = new Vector3(ring[k].x, top, ring[k].z);
                    var b = new Vector3(ring[(k + 1) % ring.Length].x, top, ring[(k + 1) % ring.Length].z);
                    float shade = 1 + Range(random, -vary, vary);
                    Face(c, b, a, topColor * shade);
                    var a2 = new Vector3(a.x, bottom, a.z);
                    var b2 = new Vector3(b.x, bottom, b.z);
                    Face(a, b, b2, side);
                    Face(a, b2, a2, side);
                }
            }
            Color sand = Rgb(214, 192, 142), sandSide = Rgb(168, 146, 104);
            foreach (JObject hex in hexes)
            {
                var random = new System.Random(seed + (int)hex["id"] * 7919);
                var center = HexCenter((int)hex["q"], (int)hex["r"]);
                var corners = Corners(center);
                var shelf = new Vector3[6];
                var slab = new Vector3[6];
                for (int i = 0; i < 6; i++)
                {
                    shelf[i] = center + (corners[i] - center) * 1.1f;
                    slab[i] = center + (corners[i] - center) * .965f;
                }
                Prism(center, shelf, TileTop - .05f * Radius, -.4f, sand, sandSide, random, .03f);
                Color top = TerrainTop((string)hex["terrain"]);
                Prism(center, slab, TileTop, TileTop - .06f * Radius, top, top * .6f, random, .07f);
            }
            if (tilesMesh != null) Destroy(tilesMesh);
            var mesh = tilesMesh = new Mesh { name = "Island tiles", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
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

        private TextMesh Label(string value, Transform parent, Vector3 position, float size, Color color)
        {
            var text = new GameObject("Label " + value).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = position;
            text.transform.localRotation = Quaternion.Euler(90, 0, 0);
            text.text = value;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 96;
            text.characterSize = size / 9.6f;
            text.color = color;
            if (font != null) { text.font = font; text.GetComponent<Renderer>().sharedMaterial = font.material; }
            return text;
        }

        private void Token(JToken value, Vector3 center)
        {
            bool red = (int)value == 6 || (int)value == 8;
            Color ink = red ? Rgb(168, 28, 28) : Rgb(30, 26, 22);
            var c = center + Vector3.up * .02f * Radius;
            Shape(PrimitiveType.Cylinder, "Ivory token", terrainRoot, c, new Vector3(.46f * Radius, .02f * Radius, .46f * Radius), Rgb(236, 226, 198));
            Label((string)value, terrainRoot, c + new Vector3(0, .022f * Radius, .03f * Radius), .2f * Radius, ink);
            int count = Pips(value);
            for (int k = 0; k < count; k++)
            {
                float x = (k - (count - 1) * .5f) * .055f * Radius;
                Shape(PrimitiveType.Cylinder, "Odds pip", terrainRoot, c + new Vector3(x, .021f * Radius, -.13f * Radius), new Vector3(.032f * Radius, .005f * Radius, .032f * Radius), ink);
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
            var m = (a + b) * .5f;
            var outward = m - HexCenter((int)tile["q"], (int)tile["r"]);
            outward.y = 0;
            outward.Normalize();
            var side = Vector3.Cross(Vector3.up, outward);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            Color timber = Rgb(125, 86, 48), pale = Rgb(177, 137, 84);
            // An attached timber landing: it overlaps the sand, then runs out over the water on piles.
            Vector3 start = m - outward * .22f * Radius + Vector3.up * .025f * Radius;
            Vector3 end = m + outward * .94f * Radius - Vector3.up * .05f * Radius;
            for (int i = 0; i <= 18; i++)
            {
                var p = Vector3.Lerp(start, end, i / 18f);
                var plank = Shape(PrimitiveType.Cube, "Plank", terrainRoot, p, new Vector3(.24f * Radius, .024f * Radius, .067f * Radius), i % 3 != 0 ? timber : pale);
                plank.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                if (i % 3 == 0 && i > 3)
                    foreach (int sign in new[] { -1, 1 })
                        Shape(PrimitiveType.Cylinder, "Pile", terrainRoot, p + side * sign * .105f * Radius - Vector3.up * .17f, new Vector3(.032f * Radius, .17f, .032f * Radius), timber);
            }
            foreach (int sign in new[] { -1, 1 })
            {
                var rail = Shape(PrimitiveType.Cube, "Rail", terrainRoot, (start + end) * .5f + side * sign * .11f * Radius + Vector3.up * .1f * Radius, new Vector3(.018f * Radius, .018f * Radius, 1.15f * Radius), pale);
                rail.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            }
            var random = new System.Random((int)harbor["hex"] * 31 + (int)harbor["id"]);
            string[] boats = { "Boat", "BoatSloop", "BoatStriped" };
            art.Place("village", boats[random.Next(3)], terrainRoot, m + outward * .95f * Radius + side * .3f * Radius + Vector3.down * .42f, yaw + 90, .3f * Radius, true);
            var plaque = m + outward * .72f * Radius + Vector3.up * .02f * Radius;
            Shape(PrimitiveType.Cylinder, "Harbour plaque", terrainRoot, plaque, new Vector3(.36f * Radius, .02f * Radius, .36f * Radius), Rgb(236, 226, 198));
            string kind = (string)harbor["kind"];
            bool any = string.IsNullOrEmpty(kind) || kind == "any";
            Label(any ? "3:1" : "2:1\n" + ResourceName(kind), terrainRoot, plaque + Vector3.up * .025f * Radius, (any ? .12f : .075f) * Radius, Rgb(40, 32, 24));
        }

        public void Build(JObject state)
        {
            Clear(terrainRoot);
            var hexes = (JArray)state["board"]["hexes"];
            int seed = SeedOf((string)state["config"]["seed"]);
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
                var rotation = Quaternion.LookRotation(b - a);
                float length = Vector3.Distance(a, b) - .06f * Radius;
                Color owner = Palette.Player((string)players[(int)road.Value]["color"]);
                Shape(PrimitiveType.Cube, "Road bed", pieceRoot, (a + b) * .5f + Vector3.up * .03f * Radius, new Vector3(.1f * Radius, .05f * Radius, length), ink).transform.localRotation = rotation;
                Shape(PrimitiveType.Cube, "Road", pieceRoot, (a + b) * .5f + Vector3.up * .045f * Radius, new Vector3(.075f * Radius, .05f * Radius, length - .03f * Radius), owner).transform.localRotation = rotation;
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
                Shape(PrimitiveType.Cylinder, "Owner seal", pieceRoot, p + Vector3.up * .01f * Radius, new Vector3(2 * disc, .015f * Radius, 2 * disc), color);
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
            Clear(targetRoot);
            foreach (JToken action in actions)
            {
                Vector3 position;
                if (action["vertex"] != null) position = Vertex((string)action["vertex"], .55f);
                else if (action["edge"] != null)
                {
                    string[] ends = ((string)action["edge"]).Split('|');
                    position = (Vertex(ends[0], .55f) + Vertex(ends[1], .55f)) * .5f;
                }
                else if (action["hex"] != null)
                {
                    int hex = (int)action["hex"];
                    var state = GetComponent<CatnightApp>().Match.State;
                    var tile = (JObject)state["board"]["hexes"][hex];
                    position = HexCenter((int)tile["q"], (int)tile["r"], .55f);
                }
                else continue;
                var marker = Shape(PrimitiveType.Sphere, "Build here", targetRoot, position, Vector3.one * .42f, Palette.Brass);
                var collider = marker.AddComponent<SphereCollider>();
                targets.Add(collider, action);
            }
        }

        private void OnDestroy()
        {
            if (seaMesh != null) Destroy(seaMesh);
            if (tilesMesh != null) Destroy(tilesMesh);
            foreach (var material in materials.Values) Destroy(material);
        }
    }
}
