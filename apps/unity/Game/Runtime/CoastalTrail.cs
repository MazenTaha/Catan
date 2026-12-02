using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Catnight
{
    public sealed class CoastalTrail : MonoBehaviour
    {
        private static readonly Vector2[] VillageToLookout =
        {
            new Vector2(-20,-7), new Vector2(-6,4), new Vector2(10,10), new Vector2(25,20),
            new Vector2(35,25), new Vector2(55,25), new Vector2(55,40), new Vector2(37,40)
        };
        private static readonly Vector2[] VillageToLanding =
        {
            new Vector2(-6,4), new Vector2(-6,-19), new Vector2(-22,-20), new Vector2(-22,-41)
        };
        internal static IReadOnlyList<Vector2> LookoutRoute => VillageToLookout;
        internal static IReadOnlyList<Vector2> LandingRoute => VillageToLanding;
        private static readonly Color Grass = Palette.Hex("#6C8946").linear;
        private static readonly Color ShadeMoss = Palette.Hex("#48623F").linear;
        private static readonly Color PathColor = Palette.Hex("#B79A68").linear;
        private static readonly Color Sand = Palette.Hex("#D6BA7E").linear;
        private static readonly Color Rock = Palette.Hex("#8F8673").linear;
        private readonly List<Material> materials = new List<Material>();
        private Mesh terrain;
        private Light previousSun;
        private Color skyBefore, equatorBefore, groundBefore, fogColorBefore;
        private bool wasFogged;
        private float fogDensityBefore;
        private FogMode fogModeBefore;
        public CoastWalker Walker { get; private set; }
        public Vector3 VillageStart { get; private set; }

        private static float Shore(float x) => -24f + 2.8f * Mathf.Sin(x * .09f) + 1.1f * Mathf.Sin(x * .27f);

        public static float Height(float x, float z)
        {
            float ridge = Mathf.Exp(-Mathf.Pow((x - 42f) / 21f, 2f) - Mathf.Pow((z - 43f) / 20f, 2f));
            float hummocks = Mathf.PerlinNoise(x * .034f + 22f, z * .034f + 17f);
            float inland = .22f + hummocks * .54f + ridge * 10.6f;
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

        private static float DistanceToPath(Vector2 point) =>
            Mathf.Min(DistanceToRoute(point, VillageToLookout), DistanceToRoute(point, VillageToLanding));

        public void Build(bool playerInput = true)
        {
            CaptureLighting();
            CreateLight();
            CreateTerrain();
            CreateWater();
            CreateVillage();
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

        private GameObject Model(string name, Vector2 point, float yaw, float scale)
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
            var homes = new[] { new Vector2(-26,-14), new Vector2(-15,6), new Vector2(2,-4), new Vector2(12,21), new Vector2(19,8), new Vector2(31,6) };
            foreach (var home in homes)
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
                if (DistanceToPath(point) < 3.4f || spaced.Any(x => Vector2.Distance(x, point) < 3.8f) ||
                    homes.Any(x => Vector2.Distance(x, point) < 5.1f)) continue;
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

        private Material Surface(Color color)
        {
            var material = new Material(Resources.Load<Material>("TableSurface")) { color = color };
            material.SetFloat("_Smoothness", .20f);
            materials.Add(material);
            return material;
        }

        private GameObject Box(string name, Vector3 point, Vector3 dimensions, Material surface, bool block = true)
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

        private void CreateLanding()
        {
            var timber = Surface(Palette.Hex("#6F4C32"));
            var boards = Surface(Palette.Hex("#936C44"));
            // Put the collision surface at the tops of the planks, including where the deck meets land.
            Box("Continuous landing deck", new Vector3(-22, .075f, -32.3f), new Vector3(3.5f, .43f, 20.8f), timber);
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
            foreach (var material in materials) Destroy(material);
        }
    }
}
