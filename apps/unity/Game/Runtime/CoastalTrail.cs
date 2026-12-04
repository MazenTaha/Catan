using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Catnight
{
    public sealed class CoastalTrail : MonoBehaviour
    {
        internal static readonly Vector2[] VillageToLookout =
        {
            new Vector2(-20,-7), new Vector2(-6,4), new Vector2(10,10), new Vector2(25,20),
            new Vector2(35,25), new Vector2(55,25), new Vector2(55,40), new Vector2(37,40)
        };
        // Onto the landing deck at its landward end, level with the sand (its side stands too high to step up).
        internal static readonly Vector2[] VillageToLanding =
        {
            new Vector2(-6,4), new Vector2(-6,-19), new Vector2(-22,-23), new Vector2(-22,-41)
        };
        private static readonly Color Grass = Palette.Hex("#6C8946").linear;
        private static readonly Color ShadeMoss = Palette.Hex("#48623F").linear;
        private static readonly Color PathColor = Palette.Hex("#B79A68").linear;
        private static readonly Color Sand = Palette.Hex("#D6BA7E").linear;
        private static readonly Color Rock = Palette.Hex("#8F8673").linear;
        private readonly List<Material> materials = new List<Material>();
        private Mesh terrain, creekWater;
        private Light previousSun;
        private Color skyBefore, equatorBefore, groundBefore, fogColorBefore;
        private bool wasFogged;
        private float fogDensityBefore;
        private FogMode fogModeBefore;
        public CoastWalker Walker { get; private set; }
        public Vector3 VillageStart { get; private set; }
        /// <summary>The reworked models along the walk, or null when they are not staged.</summary>
        public CoastScenery Scenery { get; private set; }

        /// <summary>Fixed views over each part of the walk, for screenshots: eye and target.</summary>
        public static readonly (string name, Vector3 eye, Vector3 target)[] Views =
        {
            ("overview", new Vector3(8, 105, -62), new Vector3(8, 0, 10)),
            ("village", new Vector3(-16, 7, -20), new Vector3(4, 2, 4)),
            ("square", new Vector3(-8, 3.2f, -8), new Vector3(0, 1.5f, 0)),
            ("farm", new Vector3(26, 9, -24), new Vector3(42, 3, -4)),
            ("harbour", new Vector3(-2, 6, -14), new Vector3(-10, 0, -36)),
            ("hall", new Vector3(-17, 10.5f, 19), new Vector3(-17, 1.5f, 30)),
            ("hall-inside", new Vector3(-17, 2.0f, 26.6f), new Vector3(-17, 1.7f, 35)),
            ("yard-pasture", new Vector3(-10, 6, 5), new Vector3(-6, 1.5f, 28)),
            ("creek", new Vector3(-22, 5, 10), new Vector3(-32, 1, 26)),
            ("woods", new Vector3(-30, 6, -4), new Vector3(-46, 2, 12)),
            ("mine", new Vector3(22, 12, 24), new Vector3(29, 6, 40)),
        };

        internal static float Shore(float x) => -24f + 2.8f * Mathf.Sin(x * .09f) + 1.1f * Mathf.Sin(x * .27f);

        /// <summary>The creek's centre line: it runs from the hills west of the village to the sea.</summary>
        internal static float CreekX(float z) => -33f + 3.5f * Mathf.Sin(z * .09f);

        private static float CreekDepth(float x, float z)
        {
            float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(56f, 48f, z));
            float across = (x - CreekX(z)) / 1.7f;
            return 1.2f * fade * Mathf.Exp(-across * across);
        }

        public static float Height(float x, float z)
        {
            float ridge = Mathf.Exp(-Mathf.Pow((x - 42f) / 21f, 2f) - Mathf.Pow((z - 43f) / 20f, 2f));
            float hummocks = Mathf.PerlinNoise(x * .034f + 22f, z * .034f + 17f);
            float inland = .22f + hummocks * .54f + ridge * 10.6f - (CoastScenery.Available ? CreekDepth(x, z) : 0);
            float edge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6, 3.4f, z - Shore(x)));
            return Mathf.Lerp(-3.3f, inland, edge);
        }

        public static Vector3 Ground(Vector2 point, float clearance = 0) =>
            new Vector3(point.x, Height(point.x, point.y) + clearance, point.y);

        private static float DistanceToRoute(Vector2 point, Vector2[] route)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 a = route[i - 1], ab = route[i] - a;
                Vector2 nearest = a + ab * Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(point, nearest));
            }
            return best;
        }

        internal static float DistanceToPath(Vector2 point) =>
            Mathf.Min(DistanceToRoute(point, VillageToLookout), DistanceToRoute(point, VillageToLanding));

        internal static Vector2 NearestOnPath(Vector2 point)
        {
            Vector2 best = point;
            float bestDistance = float.PositiveInfinity;
            foreach (var route in new[] { VillageToLookout, VillageToLanding })
                for (int i = 1; i < route.Length; i++)
                {
                    Vector2 a = route[i - 1], ab = route[i] - a;
                    Vector2 nearest = a + ab * Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
                    float distance = Vector2.Distance(point, nearest);
                    if (distance < bestDistance) { bestDistance = distance; best = nearest; }
                }
            return best;
        }

        public void Build(bool playerInput = true)
        {
            CaptureLighting();
            CreateLight();
            CreateTerrain();
            CreateWater();
            if (CoastScenery.Available)
            {
                CreateCreekWater();
                Scenery = new CoastScenery(this, transform);
                Scenery.Build();
            }
            else CreateVillage();
            CreateLanding();
            CreateLookout();
            Physics.SyncTransforms();

            var camera = new GameObject("Island camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex("#ACCFE3");
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 350;
            var player = new GameObject("Walking knight");
            player.transform.SetParent(transform, false);
            Walker = player.AddComponent<CoastWalker>();
            VillageStart = Ground(VillageToLookout[0], .08f);
            camera.transform.SetPositionAndRotation(VillageStart + new Vector3(-4, 2.4f, -4), Quaternion.Euler(11, 53, 0));
            Walker.Initialize(camera, VillageStart, 53f);
            Walker.ReadInput = playerInput;
        }

        private void CaptureLighting()
        {
            previousSun = RenderSettings.sun;
            skyBefore = RenderSettings.ambientSkyColor;
            equatorBefore = RenderSettings.ambientEquatorColor;
            groundBefore = RenderSettings.ambientGroundColor;
            wasFogged = RenderSettings.fog;
            fogColorBefore = RenderSettings.fogColor;
            fogDensityBefore = RenderSettings.fogDensity;
            fogModeBefore = RenderSettings.fogMode;
        }

        private void CreateLight()
        {
            var sun = new GameObject("Coastal afternoon", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(36f, -33f, 0);
            sun.type = LightType.Directional;
            sun.color = Palette.Hex("#FFE2B0");
            sun.intensity = 1.27f;
            sun.shadows = LightShadows.Soft;
            sun.shadowNormalBias = .22f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#B6CEE3");
            RenderSettings.ambientEquatorColor = Palette.Hex("#9BAA95");
            RenderSettings.ambientGroundColor = Palette.Hex("#70655A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.Hex("#ACCFE3");
            RenderSettings.fogDensity = .006f;
        }

        private void CreateTerrain()
        {
            const int width = 131, depth = 116;
            var vertices = new Vector3[width * depth];
            var colors = new Color[vertices.Length];
            var indices = new int[(width - 1) * (depth - 1) * 6];
            int index = 0;
            for (int row = 0; row < depth; row++) for (int column = 0; column < width; column++)
            {
                int cell = row * width + column;
                float x = column - 55f, z = row - 46f;
                vertices[cell] = new Vector3(x, Height(x, z), z);
                float field = Mathf.PerlinNoise(x * .19f + 30, z * .19f + 80);
                Color color = Color.Lerp(ShadeMoss, Grass, field * .8f + .15f);
                color = Color.Lerp(color, Rock, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.5f, 10.2f, vertices[cell].y)) * .65f);
                color = Color.Lerp(Sand, color, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1.3f, 7.3f, z - Shore(x))));
                float distance = DistanceToPath(new Vector2(x, z));
                if (CoastScenery.Available) color = Color.Lerp(color, ShadeMoss * .62f, Mathf.Clamp01(CreekDepth(x, z) / 1.2f) * .75f);
                colors[cell] = Color.Lerp(color, PathColor * (.86f + field * .23f), 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.05f, 2.2f, distance)));
                colors[cell].a = 1;
                if (column == width - 1 || row == depth - 1) continue;
                indices[index++] = cell;
                indices[index++] = cell + width;
                indices[index++] = cell + 1;
                indices[index++] = cell + 1;
                indices[index++] = cell + width;
                indices[index++] = cell + width + 1;
            }

            terrain = new Mesh { name = "Coast terrain with continuous collision" };
            terrain.vertices = vertices;
            terrain.colors = colors;
            terrain.triangles = indices;
            terrain.RecalculateNormals();
            var surface = new GameObject("Coastal ground", typeof(MeshRenderer), typeof(MeshFilter), typeof(MeshCollider));
            surface.transform.SetParent(transform, false);
            surface.GetComponent<MeshFilter>().sharedMesh = terrain;
            surface.GetComponent<MeshCollider>().sharedMesh = terrain;
            var cubic = Resources.Load<GameObject>("Generated/Art/SlateOutcrop");
            var shader = cubic.GetComponentInChildren<Renderer>().sharedMaterial.shader;
            var ground = new Material(shader);
            materials.Add(ground);
            surface.GetComponent<MeshRenderer>().sharedMaterial = ground;
        }

        private void CreateWater()
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Sea";
            water.transform.SetParent(transform, false);
            water.transform.localPosition = new Vector3(0, -.37f, -30f);
            water.transform.localScale = new Vector3(48, 1, 36);
            Destroy(water.GetComponent<Collider>());
            var material = new Material(Resources.Load<Shader>("Rendering/BoardWater"));
            material.SetColor("_Shallows", Palette.Hex("#4F9D9E"));
            material.SetColor("_Deep", Palette.Hex("#1E5679"));
            material.SetColor("_Foam", Palette.Hex("#AED1C8"));
            materials.Add(material);
            water.GetComponent<Renderer>().sharedMaterial = material;
        }

        internal GameObject Model(string name, Vector2 point, float yaw, float scale)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(transform, false);
            instance.transform.SetPositionAndRotation(Ground(point), Quaternion.Euler(0, yaw, 0));
            instance.transform.localScale = Vector3.one * scale;
            Instantiate(Resources.Load<GameObject>("Generated/Art/" + name), instance.transform, false);
            return instance;
        }

        private void CreateVillage()
        {
            foreach (var home in new[] { new Vector2(-24,-13), new Vector2(-13,-2), new Vector2(1,-4), new Vector2(12,21), new Vector2(19,9), new Vector2(31,6) })
            {
                var cottage = Model("CoastalCottage", home, 0, .86f);
                foreach (var filter in cottage.GetComponentsInChildren<MeshFilter>())
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }

            var random = new System.Random(449);
            var spaced = new List<Vector2>();
            for (int attempt = 0; attempt < 160 && spaced.Count < 37; attempt++)
            {
                var point = new Vector2((float)random.NextDouble() * 95f - 36f, (float)random.NextDouble() * 67f - 11f);
                if (DistanceToPath(point) < 3.4f || spaced.Any(x => Vector2.Distance(x, point) < 3.8f)) continue;
                bool high = Height(point.x, point.y) > 4.5f;
                string name = high ? "SlateOutcrop" : spaced.Count % 4 == 0 ? "BlossomTree" : "HearthOak";
                var scenery = Model(name, point, (float)random.NextDouble() * 360, high ? .85f : .75f);
                var trunk = scenery.AddComponent<CapsuleCollider>();
                trunk.radius = high ? .67f : .36f;
                trunk.height = high ? 1.34f : 3.7f;
                trunk.center = Vector3.up * (trunk.height * .5f);
                spaced.Add(point);
            }

            for (int i = 0; i < 12; i++)
            {
                Vector2 shore = new Vector2(-37f + i * 5f, -16f + Mathf.Sin(i * 1.9f) * 1.3f);
                if (DistanceToPath(shore) > 2.6f) Model("SlateOutcrop", shore, i * 61f, .22f + (i % 3) * .08f);
            }
        }

        internal Material Surface(Color color)
        {
            var material = new Material(Resources.Load<Material>("TableSurface")) { color = color };
            material.SetFloat("_Smoothness", .20f);
            materials.Add(material);
            return material;
        }

        internal GameObject Box(string name, Vector3 point, Vector3 dimensions, Material surface, bool block = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(transform, false);
            box.transform.localPosition = point;
            box.transform.localScale = dimensions;
            box.GetComponent<Renderer>().sharedMaterial = surface;
            if (!block) Destroy(box.GetComponent<Collider>());
            return box;
        }

        private void CreateCreekWater()
        {
            // A strip of water along the creek bed, falling with it to the sea.
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (float z = 51; z > -30; z -= 1)
            {
                float x = CreekX(z), y = Height(x, z) + .5f;
                if (y < -.36f) break;
                vertices.Add(new Vector3(x - 1.25f, y, z));
                vertices.Add(new Vector3(x + 1.25f, y, z));
                int n = vertices.Count;
                if (n < 4) continue;
                indices.AddRange(new[] { n - 4, n - 2, n - 3, n - 3, n - 2, n - 1 });
            }
            var mesh = new Mesh { name = "Creek water" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            var creek = new GameObject("Creek", typeof(MeshFilter), typeof(MeshRenderer));
            creek.transform.SetParent(transform, false);
            creek.GetComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Resources.Load<Shader>("Rendering/BoardWater"));
            material.SetColor("_Shallows", Palette.Hex("#5AA6A0"));
            material.SetColor("_Deep", Palette.Hex("#2D6E7E"));
            material.SetColor("_Foam", Palette.Hex("#B9DAD0"));
            materials.Add(material);
            creek.GetComponent<MeshRenderer>().sharedMaterial = material;
            creekWater = mesh;
        }

        private void CreateLanding()
        {
            var timber = Surface(Palette.Hex("#6F4C32"));
            var boards = Surface(Palette.Hex("#936C44"));
            Box("Continuous landing deck", new Vector3(-22, .02f, -32.3f), new Vector3(3.5f, .43f, 20.8f), timber);
            for (int i = 0; i < 37; i++)
                Box("Dock plank", new Vector3(-22, .245f, -42.5f + i * .55f), new Vector3(3.55f, .10f, .51f), boards, false);
            for (int i = 0; i < 6; i++) foreach (float side in new[] { -1.57f, 1.57f })
                Box("Seated pier piling", new Vector3(-22 + side, -1.13f, -41f + i * 3.47f), new Vector3(.27f, 3.1f, .27f), timber);
        }

        private void CreateLookout()
        {
            Vector2 ridge = VillageToLookout[VillageToLookout.Length - 1];
            for (int i = 0; i < 4; i++)
            {
                var seat = Model("StoneWall", ridge + new Vector2(-4.6f + i * 2.8f, 3.8f), 0, .8f);
                var collider = seat.AddComponent<BoxCollider>();
                collider.size = new Vector3(3.2f, 1.2f, .6f);
                collider.center = Vector3.up * .54f;
            }
        }

        private void OnDestroy()
        {
            RenderSettings.sun = previousSun;
            RenderSettings.ambientSkyColor = skyBefore;
            RenderSettings.ambientEquatorColor = equatorBefore;
            RenderSettings.ambientGroundColor = groundBefore;
            RenderSettings.fog = wasFogged;
            RenderSettings.fogColor = fogColorBefore;
            RenderSettings.fogDensity = fogDensityBefore;
            RenderSettings.fogMode = fogModeBefore;
            if (terrain != null) Destroy(terrain);
            if (creekWater != null) Destroy(creekWater);
            foreach (var material in materials) Destroy(material);
        }
    }
}
