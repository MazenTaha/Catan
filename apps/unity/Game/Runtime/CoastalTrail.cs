using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Catnight
{
    [DefaultExecutionOrder(450)]
    public sealed partial class CoastalTrail : MonoBehaviour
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
        private static readonly Vector2[] VillageToPasture =
        {
            new Vector2(-6,4), new Vector2(-8,14), new Vector2(-18,18), new Vector2(-25,23), new Vector2(-25,27)
        };
        private static readonly Vector2[] WoodlandPath =
        {
            new Vector2(25,20), new Vector2(22,33), new Vector2(15,46), new Vector2(3,48)
        };
        private static readonly Vector2 RuinSite = new Vector2(38.8f, 46.1f);
        private static readonly Vector2 VillageHorseYard = new Vector2(-18.2f, -8.2f);
        private static readonly Vector2 PastureHorseYard = new Vector2(-13.6f, 21.3f);
        private static readonly Vector2[][] Walkways = { VillageToLookout, VillageToLanding, VillageToPasture, WoodlandPath };
        internal static IReadOnlyList<Vector2> LookoutRoute => VillageToLookout;
        internal static IReadOnlyList<Vector2> LandingRoute => VillageToLanding;
        internal static IReadOnlyList<Vector2> PastureRoute => VillageToPasture;
        internal static IReadOnlyList<Vector2> ForestRoute => WoodlandPath;
        private static readonly Color Grass = Palette.Hex("#65A943").linear;
        private static readonly Color SunlitGrass = Palette.Hex("#87B953").linear;
        private static readonly Color ShadeMoss = Palette.Hex("#30784D").linear;
        private static readonly Color PathColor = Palette.Hex("#BD9167").linear;
        private static readonly Color Sand = Palette.Hex("#EDCD91").linear;
        private static readonly Color Rock = Palette.Hex("#7787A0").linear;
        private static readonly Color DayHorizon = Palette.Hex("#A5D8F3");
        private readonly List<Material> materials = new List<Material>();
        private Mesh terrain;
        private Light previousSun;
        private Material previousSkybox;
        private Camera walkCamera;
        private Color skyBefore, equatorBefore, groundBefore, fogColorBefore;
        private bool wasFogged;
        private float fogDensityBefore;
        private FogMode fogModeBefore;
        public CoastWalker Walker { get; private set; }
        public Vector3 VillageStart { get; private set; }

        // Keep this signed coastline in step with the foam profile in CoastWater.shader.
        internal static float ShoreDistance(float x, float z)
        {
            float south = z + 24f - 2.8f * Mathf.Sin(x * .09f) - 1.1f * Mathf.Sin(x * .27f);
            float side = 68f - Mathf.Abs(x - 7f) + 4f * Mathf.Sin(z * .17f);
            float north = 68f - z + 4f * Mathf.Sin(x * .12f);
            return Mathf.Min(south, side, north);
        }

        public static float Height(float x, float z)
        {
            float ridge = Mathf.Exp(-Mathf.Pow((x - 42f) / 21f, 2f) - Mathf.Pow((z - 43f) / 20f, 2f));
            float backbone = Mathf.Exp(-Mathf.Pow((x - 24f) / 20f, 2f) - Mathf.Pow((z - 58f) / 11f, 2f));
            float wooded = Mathf.Exp(-Mathf.Pow((x + 43f) / 18f, 2f) - Mathf.Pow((z - 45f) / 22f, 2f));
            float hummocks = Mathf.PerlinNoise(x * .034f + 22f, z * .034f + 17f);
            float inland = .22f + hummocks * .64f + ridge * 10.6f + backbone * 11.6f + wooded * 5.2f;
            float footing = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.1f, 8.4f, Vector2.Distance(new Vector2(x, z), RuinSite)));
            inland = Mathf.Lerp(inland, 12.64f, footing);
            float edge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6, 3.4f, ShoreDistance(x, z)));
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
            Mathf.Min(Mathf.Min(DistanceToRoute(point, VillageToLookout), DistanceToRoute(point, VillageToLanding)),
                Mathf.Min(DistanceToRoute(point, VillageToPasture), DistanceToRoute(point, WoodlandPath)));

        public void Build(bool playerInput = true)
        {
            CaptureLighting();
            CreateLight();
            CreateTerrain();
            CreateWater();
            CreateVillage();
            CreateLanding();
            CreateCountryside();
            var mounts = new[]
            {
                AddHorse("Bay riding horse", VillageHorseYard, 52, Color.white),
                AddHorse("Chestnut riding horse", PastureHorseYard, 174, new Color(1.38f,.82f,.60f))
            };
            Physics.SyncTransforms();

            var camera = new GameObject("Island camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            walkCamera = camera;
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.Skybox;
            // Reserve the table's multisampling cost for the table camera.
            camera.allowMSAA = false;
            camera.backgroundColor = DayHorizon;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 650;
            var player = new GameObject("Walking knight");
            player.transform.SetParent(transform, false);
            Walker = player.AddComponent<CoastWalker>();
            VillageStart = Ground(VillageToLookout[0], .08f);
            camera.transform.SetPositionAndRotation(VillageStart + new Vector3(-4, 2.4f, -4), Quaternion.Euler(11, 53, 0));
            Walker.Initialize(camera, VillageStart, 53f, mounts);
            Walker.Sound = player.AddComponent<CoastSound>();
            Walker.Sound.Initialize();
            Walker.ReadInput = playerInput;
        }

        private CoastHorse AddHorse(string name, Vector2 point, float yaw, Color coat)
        {
            var mount = new GameObject(name).AddComponent<CoastHorse>();
            mount.transform.SetParent(transform, false);
            mount.Initialize(Ground(point), yaw, coat);
            return mount;
        }

        private void CaptureLighting()
        {
            previousSun = RenderSettings.sun;
            previousSkybox = RenderSettings.skybox;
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
            var sun = new GameObject("Coastal daylight", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(43f, -49f, 0);
            sun.type = LightType.Directional;
            sun.color = Palette.Hex("#FFF1DB");
            sun.intensity = 1.30f;
            sun.shadows = LightShadows.Soft;
            sun.shadowNormalBias = .22f;
            RenderSettings.sun = sun;
            var sky = new Material(Resources.Load<Shader>("Rendering/CoastSky"));
            sky.SetVector("_Sun", -sun.transform.forward);
            sky.SetColor("_Zenith", Palette.Hex("#337DCF"));
            sky.SetColor("_Horizon", DayHorizon);
            sky.SetColor("_Cloud", Palette.Hex("#FFF8F1"));
            materials.Add(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#BCDAFF");
            RenderSettings.ambientEquatorColor = Palette.Hex("#8DAEC8");
            RenderSettings.ambientGroundColor = Palette.Hex("#878675");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = DayHorizon;
            RenderSettings.fogDensity = .0058f;
        }

        private void CreateTerrain()
        {
            const int width = 226, depth = 185;
            var vertices = new Vector3[width * depth];
            var colors = new Color[vertices.Length];
            var layers = new List<Vector4>(vertices.Length);
            var indices = new int[(width - 1) * (depth - 1) * 6];
            int index = 0;
            for (int row = 0; row < depth; row++) for (int column = 0; column < width; column++)
            {
                int cell = row * width + column;
                float x = column * .83f - 84f, z = row * .83f - 57f;
                vertices[cell] = new Vector3(x, Height(x, z), z);
                float field = Mathf.PerlinNoise(x * .19f + 30, z * .19f + 80);
                float broad = Mathf.PerlinNoise(x * .049f + 5, z * .049f + 9);
                float meadow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .68f, broad));
                Color color = Color.Lerp(ShadeMoss, Grass, .34f + meadow * .66f);
                color = Color.Lerp(color, SunlitGrass, Mathf.SmoothStep(0, .56f, field * meadow));
                float rocky = Mathf.SmoothStep(0, .84f, Mathf.InverseLerp(4.3f, 14f, vertices[cell].y) * (.74f + field * .54f));
                float sandy = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.7f, 5.9f, ShoreDistance(x, z)));
                color = Color.Lerp(Color.Lerp(color, Rock, rocky), Sand, sandy);
                float distance = DistanceToPath(new Vector2(x, z));
                float path = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.87f, 1.86f + .38f * field, distance));
                colors[cell] = Color.Lerp(color, PathColor * (.83f + field * .27f), path * (1 - sandy * .8f));
                colors[cell].a = 1;
                layers.Add(new Vector4((1 - rocky) * (1 - sandy) * (1 - path), path * (1 - sandy),
                    rocky * (1 - sandy) * (1 - path), sandy));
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
            terrain.SetUVs(1, layers);
            terrain.triangles = indices;
            terrain.RecalculateNormals();
            var surface = new GameObject("Coastal ground", typeof(MeshRenderer), typeof(MeshFilter), typeof(MeshCollider));
            surface.transform.SetParent(transform, false);
            surface.GetComponent<MeshFilter>().sharedMesh = terrain;
            surface.GetComponent<MeshCollider>().sharedMesh = terrain;
            var cubic = Resources.Load<GameObject>("Generated/Art/SlateOutcrop");
            var shader = cubic.GetComponentInChildren<Renderer>().sharedMaterial.shader;
            var ground = new Material(shader);
            Palette.AddGroundDetail(ground);
            materials.Add(ground);
            surface.GetComponent<MeshRenderer>().sharedMaterial = ground;
        }

        private void CreateWater()
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Sea";
            water.transform.SetParent(transform, false);
            water.transform.localPosition = new Vector3(0, -.37f, -30f);
            water.transform.localScale = new Vector3(155, 1, 155);
            Destroy(water.GetComponent<Collider>());
            var material = new Material(Resources.Load<Shader>("Rendering/CoastWater"));
            material.SetColor("_Shallow", Palette.Hex("#45C8BD"));
            material.SetColor("_Deep", Palette.Hex("#1967A1"));
            material.SetColor("_Horizon", DayHorizon);
            material.SetVector("_Sun", -RenderSettings.sun.transform.forward);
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
            var homes = new[] { new Vector2(-28,-14.6f), new Vector2(-17,8.5f), new Vector2(2,-4), new Vector2(11,22), new Vector2(19,8), new Vector2(31,6) };
            float[] facing = { 34, 160, -21, 103, -52, 18 };
            for (int i = 0; i < homes.Length; i++)
            {
                var cottage = Model("CoastalCottage", homes[i], facing[i], .86f);
                SiteCottage(cottage, homes[i]);
                foreach (var filter in cottage.GetComponentsInChildren<MeshFilter>())
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
        }

        private void ScatterVillage()
        {
            var random = new System.Random(449);
            int placed = 0;
            for (int attempt = 0; attempt < 365 && placed < 37; attempt++)
            {
                var point = new Vector2((float)random.NextDouble() * 95f - 36f, (float)random.NextDouble() * 67f - 11f);
                if (DistanceToPath(point) < 3.2f || InPasture(point) || ShoreDistance(point.x, point.y) < 5.4f) continue;
                bool high = Height(point.x, point.y) > 4.5f;
                bool blossom = placed % 4 == 0;
                string name = high ? "SlateOutcrop" : blossom ? "BlossomTree" : "HearthOak";
                var prop = Model(name, point, Next(random, 0, 360), high ? Next(random,.56f,.82f) : Next(random,.57f,.78f));
                if (high) SeatRock(prop);
                if (!ApproveScenery(prop, high ? SceneryKind.Solid : SceneryKind.Tree, .60f)) continue;
                if (!high)
                {
                    PaintCanopy(prop, blossom ? new Color(1.09f, .83f, 1.12f) : new Color(.85f, 1.17f, .81f));
                    TrackFoliage(prop);
                }
                var trunk = prop.AddComponent<CapsuleCollider>();
                trunk.radius = high ? .67f : .36f;
                trunk.height = high ? 1.34f : 3.7f;
                trunk.center = Vector3.up * (trunk.height * .5f);
                placed++;
            }

            for (int i = 0; i < 12; i++)
            {
                Vector2 shore = new Vector2(-37f + i * 5f, -16f + Mathf.Sin(i * 1.9f) * 1.3f);
                if (DistanceToPath(shore) <= 2.6f) continue;
                var rock = Model("SlateOutcrop", shore, i * 61f, .22f + (i % 3) * .08f);
                SeatRock(rock);
                ApproveScenery(rock, SceneryKind.Solid);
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
            var boats = new BoardArt();
            boats.Place("village", "BoatSloop", transform, new Vector3(-25.2f, -.94f, -38f), 182, 6.3f, true);
            boats.Place("village", "BoatStriped", transform, new Vector3(-18.6f, -.88f, -33.5f), -9, 5.6f, true);
        }

        private void CreateLookout()
        {
            foreach (var point in new[] { new Vector2(29.4f,42.5f), new Vector2(32,42.5f), new Vector2(46.7f,42.5f), new Vector2(49.4f,42.5f) })
            {
                var seat = Model("StoneWall", point, 0, .8f);
                if (!ApproveScenery(seat, SceneryKind.Solid)) continue;
                var collider = seat.AddComponent<BoxCollider>();
                collider.size = new Vector3(2.12f, .87f, .53f);
                collider.center = Vector3.up * .43f;
            }
        }

        private void OnDestroy()
        {
            RenderSettings.sun = previousSun;
            RenderSettings.skybox = previousSkybox;
            RenderSettings.ambientSkyColor = skyBefore;
            RenderSettings.ambientEquatorColor = equatorBefore;
            RenderSettings.ambientGroundColor = groundBefore;
            RenderSettings.fog = wasFogged;
            RenderSettings.fogColor = fogColorBefore;
            RenderSettings.fogDensity = fogDensityBefore;
            RenderSettings.fogMode = fogModeBefore;
            if (terrain != null) Destroy(terrain);
            if (meadowMesh != null) Destroy(meadowMesh);
            foreach (var material in materials) Destroy(material);
        }
    }
}
