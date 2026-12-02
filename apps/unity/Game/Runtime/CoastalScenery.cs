using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Catnight
{
    public sealed partial class CoastalTrail
    {
        private Mesh meadowMesh;
        internal int FlockSize { get; private set; }
        private static readonly Vector2 PastureMin = new Vector2(-35, 23);
        private static readonly Vector2 PastureMax = new Vector2(-17, 37);

        private static bool InPasture(Vector2 point) =>
            point.x > PastureMin.x - 2 && point.x < PastureMax.x + 2 &&
            point.y > PastureMin.y - 2 && point.y < PastureMax.y + 2;

        internal string AreaName
        {
            get
            {
                var point = Walker.transform.position;
                if (point.z < -22) return "Saltwind Landing";
                if (InPasture(new Vector2(point.x, point.z))) return "Hearthfold Pasture";
                if (point.x > 32 && point.z > 24) return "Slatewatch Ridge";
                if (point.z > 24) return "Oakhaven Woods";
                return "Hearthbay Village";
            }
        }

        private void CreateCountryside()
        {
            var props = new BoardArt();
            CreatePasture(props);
            AddRidgeProps(props);
            CreateLookout();
            AddGardenEdges(props);
            ScatterVillage();
            AddWoodland(props);
            CreateMeadowCover();
        }

        private void CreatePasture(BoardArt props)
        {
            float x0 = PastureMin.x, x1 = PastureMax.x, z0 = PastureMin.y, z1 = PastureMax.y;
            var timber = Surface(Palette.Hex("#815D3F"));
            Fence(new Vector2(x0,z0), new Vector2(-27.2f,z0), timber);
            Fence(new Vector2(-22.7f,z0), new Vector2(x1,z0), timber);
            Fence(new Vector2(x0,z0), new Vector2(x0,z1), timber);
            Fence(new Vector2(x1,z0), new Vector2(x1,z1), timber);
            Fence(new Vector2(x0,z1), new Vector2(x1,z1), timber);
            var barn = props.Place("village", "Barn", transform, Ground(new Vector2(-31.4f,33.9f), -.10f), 20, 5.3f, true);
            RequireBuilding(barn);
            BlockProp(barn, 1);
            PlaceDressing(props, "props", "TroughA", new Vector2(-19.2f,29.3f), 90, 1.8f, true, SceneryKind.Solid);
            for (int i = 0; i < 3; i++)
                PlaceDressing(props, "village", "HayBale", new Vector2(-33.1f + i * 1.18f,30.9f), i * 32, .76f, true, SceneryKind.Solid);

            var sheepPrefab = Resources.Load<GameObject>("Generated/Art/CoastSheep");
            if (sheepPrefab == null) throw new InvalidOperationException("Stage the original coastal sheep with stage-art.");
            var pasture = new GameObject("Hearthfold flock").transform;
            pasture.SetParent(transform, false);
            Vector2[] grazing =
            {
                new Vector2(-31,26.1f), new Vector2(-27.8f,26.4f), new Vector2(-22,26),
                new Vector2(-19.3f,26), new Vector2(-30.9f,29.2f), new Vector2(-26.2f,31.6f),
                new Vector2(-22.9f,33.4f), new Vector2(-19.8f,34.4f)
            };
            for (int i = 0; i < grazing.Length; i++)
            {
                var sheep = new GameObject("Grazing sheep").AddComponent<CoastSheep>();
                sheep.transform.SetParent(pasture, false);
                sheep.transform.localRotation = Quaternion.Euler(0, 135 + i * 47 % 360, 0);
                var pivot = new GameObject("Sheep facing").transform;
                pivot.SetParent(sheep.transform, false);
                pivot.localScale = Vector3.one * (.90f + (i % 4) * .064f);
                sheep.Initialize(Instantiate(sheepPrefab, pivot, false), grazing[i], i * .73f);
            }
            FlockSize = grazing.Length;
        }

        private void Fence(Vector2 from, Vector2 to, Material timber)
        {
            int spans = Mathf.CeilToInt(Vector2.Distance(from, to) / 2.3f);
            Vector3 previous = Ground(from);
            Box("Pasture post", previous + Vector3.up * .47f, new Vector3(.21f, 1.20f, .21f), timber);
            for (int i = 1; i <= spans; i++)
            {
                Vector3 next = Ground(Vector2.Lerp(from, to, i / (float)spans));
                Box("Pasture post", next + Vector3.up * .47f, new Vector3(.21f, 1.20f, .21f), timber);
                Vector3 span = next - previous;
                foreach (float height in new[] { .36f, .78f })
                {
                    var rail = Box("Pasture rail", (next + previous) * .5f + Vector3.up * height,
                        new Vector3(.11f, .13f, span.magnitude + .06f), timber);
                    rail.transform.localRotation = Quaternion.LookRotation(span);
                }
                previous = next;
            }
        }

        private void AddGardenEdges(BoardArt props)
        {
            foreach (var point in new[] { new Vector2(-23,-11.2f), new Vector2(-16.8f,1.8f), new Vector2(1.5f,1.5f), new Vector2(-19,-20) })
            {
                var wall = Model("StoneWall", point, 58, 1.02f);
                if (!ApproveScenery(wall, SceneryKind.Solid)) continue;
                var collider = wall.AddComponent<BoxCollider>();
                collider.center = Vector3.up * .43f;
                collider.size = new Vector3(2.12f, .87f, .53f);
            }

            var seed = new System.Random(496);
            var verge = new[] { new Vector2(-24,-8), new Vector2(-16,-.6f), new Vector2(-9,1.2f), new Vector2(1,7), new Vector2(-13,-20) };
            string[] plants = { "ShrubA", "Lavender", "Poppy", "Buttercup", "Lavender", "Daisy" };
            foreach (var center in verge)
            {
                for (int i = 0; i < 6; i++)
                {
                    var point = center + new Vector2(Next(seed,-1.7f,1.7f), Next(seed,-1.2f,1.2f));
                    if (DistanceToPath(point) < 1.75f) continue;
                    PlaceDressing(props, "flora", plants[i], point, Next(seed,0,360), i == 0 ? .85f : .50f, false, SceneryKind.Plant);
                }
            }
            foreach (var point in new[] { new Vector2(-25.6f,-16.8f), new Vector2(-7.8f,-18.0f), new Vector2(2.6f,-.8f) })
                PlaceDressing(props, "props", "TroughB", point, 83, 1.35f, true, SceneryKind.Solid);

            var path = VillageToLookout[1] - VillageToLookout[0];
            for (int i = 1; i <= 18; i++)
            {
                Vector2 direction = new Vector2(path.y, -path.x).normalized;
                Vector2 point = Vector2.Lerp(VillageToLookout[0], VillageToLookout[1], i / 20f);
                point += direction * ((i % 2 == 0 ? 1 : -1) * Next(seed,.42f,.75f));
                Model("PavingStone", point, Next(seed,0,360), Next(seed,.9f,1.6f));
            }
        }

        private void AddWoodland(BoardArt props)
        {
            var random = new System.Random(964);
            int planted = 0;
            for (int attempt = 0; attempt < 340 && planted < 52; attempt++)
            {
                bool west = (attempt % 3 == 0);
                var point = west
                    ? new Vector2(Next(random,-53,-31), Next(random,31,60))
                    : new Vector2(Next(random,-14,51), Next(random,30,65));
                if (InPasture(point) || DistanceToPath(point) < 3.6f || ShoreDistance(point.x, point.y) < 6.5f ||
                    Vector2.Distance(point, RuinSite) < 7f ||
                    Vector2.Distance(point, new Vector2(37,40)) < 8.3f) continue;
                string name = planted % 4 == 0 ? "Lime" : planted % 2 == 0 ? "Fir" : "Spruce";
                var tree = props.Place("flora", name, transform, Ground(point), Next(random,0,360), Next(random,4.2f,8.6f), false);
                if (!ApproveScenery(tree, SceneryKind.Tree, .72f, point)) continue;
                TrackFoliage(tree);
                var trunk = new GameObject("Woodland trunk").transform;
                trunk.SetParent(transform, false);
                trunk.position = Ground(point, 1.3f);
                var collider = trunk.gameObject.AddComponent<CapsuleCollider>();
                collider.height = 2.6f;
                collider.radius = .29f;
                planted++;
            }
        }

        private void AddRidgeProps(BoardArt props)
        {
            var ruin = props.Place("props", "Ruin", transform, Ground(RuinSite, -.06f), -18, 7.2f, true);
            RequireBuilding(ruin);
            BlockProp(ruin, .34f);
            PlaceDressing(props, "props", "LogPile", new Vector2(7.2f,51.4f), 47, 3.1f, true, SceneryKind.Solid);
            PlaceDressing(props, "props", "AxeStump", new Vector2(1.3f,53.1f), 80, .82f, false, SceneryKind.Solid);
            PlaceDressing(props, "rocks", "CragB", new Vector2(47.6f,50.5f), 20, 6.2f, false, SceneryKind.Solid, -.85f);
            PlaceDressing(props, "rocks", "CragC", new Vector2(25,51.2f), 78, 8.2f, false, SceneryKind.Solid, -1.18f);
        }

        private void PlaceDressing(BoardArt props, string family, string name, Vector2 point, float yaw, float size,
            bool footprint, SceneryKind kind, float clearance = 0)
        {
            var model = props.Place(family, name, transform, Ground(point, clearance), yaw, size, footprint);
            if (model != null && family == "rocks") SeatRock(model);
            if (ApproveScenery(model, kind) && kind == SceneryKind.Solid) BlockProp(model, .72f);
        }

        private static void PaintCanopy(GameObject tree, Color tint)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", tint);
            foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i].name.IndexOf("Foliage", StringComparison.OrdinalIgnoreCase) >= 0)
                        renderer.SetPropertyBlock(properties, i);
            }
        }

        private void CreateMeadowCover()
        {
            var random = new System.Random(281);
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            Color dark = Palette.Hex("#487B32").linear, lit = Palette.Hex("#B1CB54").linear;
            Color[] flower = { Palette.Hex("#FFC955").linear, Palette.Hex("#FFF1D4").linear, Palette.Hex("#AD82F5").linear, Palette.Hex("#EF7A9F").linear };
            for (int attempt = 0; attempt < 7300; attempt++)
            {
                var point = new Vector2(Next(random, -50, 64), Next(random, -20, 58));
                float beside = DistanceToPath(point);
                if (beside < 1.18f || ShoreDistance(point.x, point.y) < 4.1f ||
                    (beside > 7 && Next(random,0,1) > .31f)) continue;
                if (Mathf.PerlinNoise(point.x * .22f + 44, point.y * .22f + 25) < .33f) continue;
                if (!ClearForGrass(point)) continue;
                var grass = Ground(point, -.025f);
                for (int i = 0; i < 8; i++)
                {
                    var at = grass + new Vector3(Next(random,-.24f,.24f), 0, Next(random,-.24f,.24f));
                    float angle = Next(random,0,Mathf.PI * 2);
                    Vector3 side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Next(random,.018f,.035f);
                    Vector3 tip = at + Vector3.up * Next(random,.13f,.43f) + side * Next(random,-2.4f,2.4f);
                    Blade(at - side, at + side, tip, Color.Lerp(dark, lit, Next(random,.35f,.88f)));
                    if (i == 7 && beside < 3.8f && attempt % 4 == 0)
                    {
                        Vector3 edge = side.normalized * .066f;
                        var bloom = flower[attempt % flower.Length];
                        Blade(tip - edge, tip + edge, tip + Vector3.up * .069f, bloom);
                        Blade(tip - edge, tip + edge, tip - Vector3.up * .038f, bloom);
                    }
                }
            }
            void Blade(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int index = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(color * .68f); colors.Add(color * .72f); colors.Add(color);
                indices.Add(index); indices.Add(index + 1); indices.Add(index + 2);
            }
            meadowMesh = new Mesh { name = "Wildflower verges", indexFormat = IndexFormat.UInt32 };
            meadowMesh.SetVertices(vertices);
            meadowMesh.SetColors(colors);
            meadowMesh.SetTriangles(indices, 0);
            meadowMesh.RecalculateNormals();
            var meadow = new GameObject("Grass and wildflowers", typeof(MeshFilter), typeof(MeshRenderer));
            meadow.transform.SetParent(transform, false);
            meadow.GetComponent<MeshFilter>().sharedMesh = meadowMesh;
            var material = new Material(Shader.Find("Catnight/Coast Vertex"));
            material.SetFloat("_Cull", 0);
            materials.Add(material);
            var renderer = meadow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static float Next(System.Random seed, float low, float high) =>
            Mathf.Lerp(low, high, (float)seed.NextDouble());

        private static void BlockProp(GameObject prop, float heightFraction)
        {
            if (prop == null) return;
            Bounds bounds = prop.GetComponent<MeshFilter>().sharedMesh.bounds;
            var collider = prop.AddComponent<BoxCollider>();
            collider.size = Vector3.Scale(bounds.size, new Vector3(.91f, heightFraction, .89f));
            collider.center = new Vector3(bounds.center.x, bounds.min.y + collider.size.y * .5f, bounds.center.z);
        }

        private readonly List<(Renderer renderer, Bounds volume)> foliage = new List<(Renderer, Bounds)>();

        private void TrackFoliage(GameObject tree)
        {
            foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
            {
                var bounds = renderer.bounds;
                // The trunk collision stays solid. Only the renderer disappears when the lens enters its branches.
                bounds.Expand(new Vector3(.36f, .18f, .36f));
                foliage.Add((renderer, bounds));
            }
        }

        private void LateUpdate()
        {
            if (walkCamera == null) return;
            Vector3 lens = walkCamera.transform.position;
            foreach (var piece in foliage)
            {
                float distance = piece.volume.SqrDistance(lens);
                bool hide = distance < (piece.renderer.forceRenderingOff ? .16f : .0144f);
                if (piece.renderer.forceRenderingOff != hide) piece.renderer.forceRenderingOff = hide;
            }
        }
    }
}
