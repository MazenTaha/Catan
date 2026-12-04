using System;
using System.Collections.Generic;
using UnityEngine;

namespace Catnight
{
    /// <summary>
    /// The reworked models (docs/MODEL_REWORK.md: the owner's concept art turned to 3D, cleaned to metres,
    /// base-centre origin, front +Z) placed along the coastal walk. Every staged model is used somewhere;
    /// the walking routes stay clear and nothing is placed in the sea or the creek unless it belongs there.
    /// </summary>
    public sealed class CoastScenery
    {
        public enum Solid { None, Box, Mesh, Trunk }

        private const string Folder = "Generated/Rework/";
        private readonly CoastalTrail trail;
        private readonly Transform root;
        private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Bounds> sizes = new Dictionary<string, Bounds>();
        private readonly List<(Vector2 at, float radius)> taken = new List<(Vector2, float)>();
        private readonly System.Random random = new System.Random(1203);

        public readonly HashSet<string> Used = new HashSet<string>();
        public int Placed { get; private set; }

        /// <summary>Every reworked model, by its checklist row and name.</summary>
        public static readonly string[] All =
        {
            "001_knight", "002_helm_great", "003_helm_armet", "004_helm_bascinet", "005_helm_crowned", "006_horse",
            "007_sheep", "008_robber", "009_cottage_a", "010_cottage_b", "011_cottage_c", "012_cottage_door",
            "012_cottage_door_open",
            "013_hall_a", "014_hall_b", "015_hall_c", "016_hall_door", "017_windmill", "018_windmill_sails",
            "019_millstone", "020_barn", "021_kiln", "022_mine", "023_dock_a", "024_dock_b", "025_landing_stage",
            "026_boat_cog", "027_boat_sloop", "028_boat_striped", "029_bridge_a", "030_bridge_b", "031_road_bridge",
            "032_oak", "033_oak_b", "034_lime", "035_lime_b", "036_spruce", "037_fir", "038_sapling", "039_shrub_a",
            "040_shrub_b", "041_dry_scrub", "042_grass_a", "043_grass_b", "044_daisies", "045_poppies",
            "046_buttercups", "047_lavender", "048_mushrooms_red", "049_mushrooms_brown", "050_reeds", "051_wheat_a",
            "052_wheat_b", "053_wheat_c", "054_wheat_mid", "055_wheat_far", "056_stook", "057_hay_bale",
            "059_boulder_a", "060_boulder_b", "061_boulder_c", "062_crag_a", "063_crag_b", "064_crag_c",
            "065_ore_face", "066_shoulder_ledge", "067_slate_outcrop", "070_stump_a", "071_stump_b",
            "072_axe_stump", "073_log_pile", "074_log", "075_wood_chips", "076_stakes", "077_fence_post",
            "078_fence_rail", "079_gate", "080_trough_log", "081_trough_stone", "082_brick_stack", "097_bed",
            "098_cottage_table", "099_long_table", "100_bench", "101_hall_bench", "102_chair", "103_stool",
            "104_dresser", "105_shelf", "106_bookshelf", "107_hearth", "108_barrel_a", "109_barrel_b",
            "110_grain_sack", "111_mill_bin", "112_ladder", "113_crate", "114_antler_trophy", "115_candle_wheel",
            "116_potted_plant", "117_table_plant", "118_armour_stand", "119_candles", "120_crossed_shields",
            "121_tapestry", "122_wall_banner", "123_owner_pennant", "124_sword_a", "125_shield_a", "126_dummy_a",
            "127_dummy_b", "129_robber_token", "130_number_sign",
        };

        private static readonly string[] Trees = { "032_oak", "033_oak_b", "034_lime", "035_lime_b", "036_spruce", "037_fir" };
        private static readonly string[] Shrubs = { "039_shrub_a", "040_shrub_b", "041_dry_scrub" };
        private static readonly string[] Grass = { "042_grass_a", "043_grass_b" };
        private static readonly string[] Flowers = { "044_daisies", "045_poppies", "046_buttercups", "047_lavender" };
        private static readonly string[] Wheat = { "051_wheat_a", "052_wheat_b", "053_wheat_c", "054_wheat_mid", "055_wheat_far" };
        private static readonly string[] Boulders = { "059_boulder_a", "060_boulder_b", "061_boulder_c", "067_slate_outcrop" };

        public CoastScenery(CoastalTrail trail, Transform root)
        {
            this.trail = trail;
            this.root = root;
        }

        private static bool? available;
        /// <summary>Whether the reworked models are staged (checked once; the terrain asks per vertex).</summary>
        public static bool Available => available ??= Resources.Load<GameObject>(Folder + "009_cottage_a") != null;

        public void Build()
        {
            Village();
            Farm();
            Harbour();
            HallRuin(new Vector2(-17, 30));
            TrainingYard(new Vector2(-19, 15));
            Pasture(new Vector2(4, 36));
            Creek();
            Woodcutter(new Vector2(-46, 8));
            Quarry();
            Forest();
            Meadow();
        }

        // ---------------------------------------------------------------- placing

        private GameObject Load(string id)
        {
            if (!prefabs.TryGetValue(id, out var prefab))
            {
                prefab = Resources.Load<GameObject>(Folder + id);
                prefabs[id] = prefab;
                if (prefab == null) Debug.LogWarning("Reworked model not staged: " + id);
            }
            return prefab;
        }

        /// <summary>The model's bounds in its own space (cached per model).</summary>
        private Bounds Size(string id, GameObject instance)
        {
            if (sizes.TryGetValue(id, out var cached)) return cached;
            var toLocal = instance.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool any = false;
            foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var matrix = toLocal * filter.transform.localToWorldMatrix;
                var mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = matrix.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(point, Vector3.zero); any = true; }
                    else bounds.Encapsulate(point);
                }
            }
            sizes[id] = bounds;
            return bounds;
        }

        /// <summary>
        /// Places a model on the ground at <paramref name="at"/> facing <paramref name="yaw"/>. The base sits on the
        /// lowest ground under its footprint (so slopes bury, never float) unless <paramref name="baseY"/> is given.
        /// </summary>
        public GameObject Place(string id, Vector2 at, float yaw, Solid solid = Solid.None, float scale = 1,
            float? baseY = null, float lift = 0, float pitch = 0, float roll = 0, bool claim = true)
        {
            var prefab = Load(id);
            if (prefab == null) return null;
            var item = UnityEngine.Object.Instantiate(prefab, root, false);
            item.name = id;
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            item.transform.localScale = Vector3.one;
            Bounds local = Size(id, item);
            item.transform.localScale = Vector3.one * scale;

            var rotation = Quaternion.Euler(pitch, yaw, roll);
            float y = baseY ?? LowestGround(at, rotation, local, scale);
            item.transform.localPosition = new Vector3(at.x, y + lift, at.y);
            item.transform.localRotation = rotation;

            switch (solid)
            {
                case Solid.Box:
                    var box = item.AddComponent<BoxCollider>();
                    box.center = local.center;
                    box.size = Vector3.Scale(local.size, new Vector3(.86f, 1, .86f));
                    break;
                case Solid.Mesh:
                    foreach (var filter in item.GetComponentsInChildren<MeshFilter>())
                        if (filter.sharedMesh != null) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    break;
                case Solid.Trunk:
                    var trunk = item.AddComponent<CapsuleCollider>();
                    trunk.radius = .45f / scale;
                    trunk.height = 4f / scale;
                    trunk.center = Vector3.up * (2f / scale);
                    break;
            }
            if (claim) Claim(at, Mathf.Max(local.size.x, local.size.z) * scale * .5f);
            Used.Add(id);
            Placed++;
            return item;
        }

        private static float LowestGround(Vector2 at, Quaternion rotation, Bounds local, float scale)
        {
            float lowest = CoastalTrail.Height(at.x, at.y);
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? local.min.x : local.max.x, 0, i < 2 ? local.min.z : local.max.z) * scale * .8f;
                var p = rotation * corner;
                lowest = Mathf.Min(lowest, CoastalTrail.Height(at.x + p.x, at.y + p.z));
            }
            return lowest;
        }

        private void Claim(Vector2 at, float radius) => taken.Add((at, radius));

        private bool Free(Vector2 point, float radius)
        {
            foreach (var (at, r) in taken)
                if ((at - point).sqrMagnitude < (r + radius) * (r + radius)) return false;
            return true;
        }

        /// <summary>Land away from the routes, the creek and the shore, below the ridge's top.</summary>
        private static bool OpenLand(Vector2 p, float margin)
        {
            if (p.x < -54 || p.x > 74 || p.y > 68) return false;
            if (p.y - CoastalTrail.Shore(p.x) < 4 + margin) return false;
            if (CoastalTrail.DistanceToPath(p) < 2.4f + margin) return false;
            if (Mathf.Abs(p.x - CoastalTrail.CreekX(p.y)) < 2.6f + margin && p.y < 52) return false;
            return CoastalTrail.Height(p.x, p.y) < 8.5f;
        }

        private Vector2 Random(Vector2 min, Vector2 max) =>
            new Vector2(Mathf.Lerp(min.x, max.x, (float)random.NextDouble()), Mathf.Lerp(min.y, max.y, (float)random.NextDouble()));

        private float Spin() => (float)random.NextDouble() * 360f;

        /// <summary>Scatters models from a set inside a box, keeping them apart and off the routes.</summary>
        private int Scatter(string[] ids, int count, Vector2 min, Vector2 max, float spacing, Solid solid = Solid.None,
            float jitter = .15f, Func<Vector2, bool> where = null, bool claim = true)
        {
            int placed = 0;
            for (int attempt = 0; attempt < count * 25 && placed < count; attempt++)
            {
                var p = Random(min, max);
                if (!OpenLand(p, spacing * .5f) || !Free(p, spacing) || (where != null && !where(p))) continue;
                float scale = 1 + ((float)random.NextDouble() * 2 - 1) * jitter;
                if (Place(ids[placed % ids.Length], p, Spin(), solid, scale, claim: false) == null) continue;
                if (claim) Claim(p, spacing);
                placed++;
            }
            return placed;
        }

        private static float Facing(Vector2 from, Vector2 to)
        {
            var d = to - from;
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        private static float FacingPath(Vector2 at) => Facing(at, CoastalTrail.NearestOnPath(at));

        // ---------------------------------------------------------------- the village

        private void Village()
        {
            // The six home plots of the original walk, nudged so the larger halls clear the path.
            (string id, Vector2 at)[] homes =
            {
                ("009_cottage_a", new Vector2(-24, -13)), ("010_cottage_b", new Vector2(-15, 7)),
                ("011_cottage_c", new Vector2(2, -9)), ("013_hall_a", new Vector2(5, 23)),
                ("014_hall_b", new Vector2(22, 3)), ("015_hall_c", new Vector2(36, 9)),
            };
            for (int i = 0; i < homes.Length; i++)
            {
                var (id, at) = homes[i];
                float yaw = FacingPath(at);
                // Each home belongs to a seat: its shutters and banners and its pennant take that colour.
                var colour = Palette.Players[i % Palette.Players.Length];
                Paint(Place(id, at, yaw, Solid.Box), colour);
                // The owner's pennant flies on a pole by the door.
                var side = Quaternion.Euler(0, yaw, 0) * new Vector3(id.Contains("hall") ? 6.4f : 4.9f, 0, 3.2f);
                Paint(Pennant(at + new Vector2(side.x, side.z), yaw), colour);
            }

            // The square: the knight statue on a plinth where the two routes meet, the robber's token at the turn.
            var square = new Vector2(-1.5f, -2.5f);
            float plinthTop = CoastalTrail.Height(square.x, square.y) + .55f;
            var plinth = new Vector3(square.x, plinthTop - .3f, square.y);
            trail.Box("Statue plinth", plinth, new Vector3(1.5f, .6f, 1.5f), trail.Surface(Color.grey)).GetComponent<Renderer>().enabled = false;
            var stonework = new Masonry(new System.Random(7));
            stonework.Block(plinth + Vector3.down * .1f, new Vector3(1.5f, .4f, 1.5f), 15, Masonry.Stones[0]);
            stonework.Block(plinth + Vector3.up * .2f, new Vector3(1.3f, .2f, 1.3f), 15, Masonry.Stones[2]);
            stonework.Build("Statue plinth stonework", root);
            Place("001_knight", square, Facing(square, new Vector2(-6, 4)), Solid.None, baseY: plinthTop, claim: false);
            Claim(square, 1.1f);
            Place("129_robber_token", new Vector2(-9.5f, -16.5f), 40, Solid.Box);
            Place("103_stool", new Vector2(-17.5f, 3.2f), 20);
            Place("102_chair", new Vector2(-12.3f, 3.6f), -150, Solid.Box);
            Place("116_potted_plant", new Vector2(-19.6f, -9.4f), 60, Solid.Box);
            Place("108_barrel_a", new Vector2(-28.6f, -11.2f), 0, Solid.Box);
            Place("109_barrel_b", new Vector2(-28.4f, -12.3f), 50, Solid.Box);

            // The potter's corner: kiln, bricks and a crate of tools.
            var kiln = new Vector2(17, -9);
            Place("021_kiln", kiln, Facing(kiln, new Vector2(10, 10)), Solid.Box);
            Place("082_brick_stack", kiln + new Vector2(3.6f, .6f), 15, Solid.Box);
            Place("113_crate", kiln + new Vector2(-2.9f, 1.4f), -20, Solid.Box);
            Place("012_cottage_door_open", kiln + new Vector2(.4f, 3.9f), 180, Solid.Box); // a spare door frame for a new house
        }

        private GameObject Pennant(Vector2 at, float yaw)
        {
            float ground = CoastalTrail.Height(at.x, at.y);
            trail.Box("Pennant pole", new Vector3(at.x, ground + 2.1f, at.y), new Vector3(.12f, 4.2f, .12f), trail.Surface(Palette.Hex("#6F4C32")));
            var pennant = Place("123_owner_pennant", at, yaw, baseY: ground + 3.0f, claim: false);
            Claim(at, .5f);
            return pennant;
        }

        /// <summary>Paints a model's Owner_Trim faces (made from the art's owner colour) in a seat colour.</summary>
        private static void Paint(GameObject item, Color colour)
        {
            if (item == null) return;
            foreach (var renderer in item.GetComponentsInChildren<Renderer>()) BoardArt.PaintOwner(renderer.gameObject, colour);
        }

        // ---------------------------------------------------------------- the farm

        /// <summary>
        /// The reworked horse skinned on the game's horse rig (Generated/Heroes/Horse, built from 006_horse),
        /// idling by the barn. False when that rig is not staged, so the static model stands in.
        /// </summary>
        private bool RiggedHorse(Vector2 at, float yaw)
        {
            var prefab = Resources.Load<GameObject>("Generated/Heroes/Horse/Horse");
            var clip = Resources.LoadAll<AnimationClip>("Generated/Heroes/Horse/Horse_Idle");
            AnimationClip idle = null;
            foreach (var c in clip) if (!c.name.StartsWith("__preview__", StringComparison.Ordinal)) idle = c;
            if (prefab == null || idle == null) return false;
            var horse = UnityEngine.Object.Instantiate(prefab, root, false);
            horse.name = "006_horse (rigged)";
            var rotation = Quaternion.Euler(0, yaw, 0);
            float ground = CoastalTrail.Height(at.x, at.y);
            foreach (var z in new[] { -1.1f, 1.0f })
            {
                var hoof = rotation * new Vector3(0, 0, z);
                ground = Mathf.Min(ground, CoastalTrail.Height(at.x + hoof.x, at.y + hoof.z));
            }
            horse.transform.localPosition = new Vector3(at.x, ground, at.y);
            horse.transform.localRotation = rotation;
            var body = horse.AddComponent<BoxCollider>();
            body.center = new Vector3(0, 1.0f, 0);
            body.size = new Vector3(.7f, 1.6f, 2.3f);
            horse.AddComponent<ClipLoop>().Play(idle, .7f);
            Claim(at, 1.4f);
            Used.Add("006_horse");
            Placed++;
            return true;
        }

        /// <summary>
        /// The tower's own sails were cut away in cleaning (they were fused to its front); the separate sails turn
        /// on a pivot at the hub cleaning measured (centred, 6.87 m up, a hand's width out from the front wall),
        /// and the cottage door closes the doorway the sails had hidden.
        /// </summary>
        private void MillSails(GameObject tower)
        {
            var pivot = new GameObject("Windmill sails");
            pivot.transform.SetParent(tower.transform, false);
            pivot.transform.localPosition = new Vector3(0, 6.87f, 3.87f);
            const float sailScale = .8f;
            var sails = Place("018_windmill_sails", Vector2.zero, 0, scale: sailScale, baseY: 0, claim: false);
            if (sails != null)
            {
                var b = sizes["018_windmill_sails"];
                sails.transform.SetParent(pivot.transform, false);
                sails.transform.localRotation = Quaternion.identity;
                // The cross's centre sits on the axle; the axle runs back into the tower from behind the sails.
                sails.transform.localPosition = -new Vector3(b.center.x, b.center.y, b.max.z - .45f) * sailScale;
                pivot.AddComponent<SailSpin>();
            }
            var door = Place("012_cottage_door", Vector2.zero, 0, baseY: 0, claim: false);
            if (door != null)
            {
                door.transform.SetParent(tower.transform, false);
                door.transform.localPosition = new Vector3(0, 0, 3.05f);
                door.transform.localRotation = Quaternion.identity;
            }
        }

        private void Farm()
        {
            var mill = new Vector2(47, 2);
            var tower = Place("017_windmill", mill, Facing(mill, new Vector2(35, -8)), Solid.Box);
            if (tower != null) MillSails(tower);
            Place("019_millstone", mill + new Vector2(-6.5f, -1.5f), 30, Solid.Box);
            Place("111_mill_bin", mill + new Vector2(-6.2f, 1.6f), 80, Solid.Box);
            Place("110_grain_sack", mill + new Vector2(-4.4f, -3.6f), 10, Solid.Box);
            Place("110_grain_sack", mill + new Vector2(-3.6f, -4.2f), 70, Solid.Box);

            var barn = new Vector2(29, -9);
            float barnYaw = Facing(barn, new Vector2(40, -4));
            Place("020_barn", barn, barnYaw, Solid.Box);
            var beside = Quaternion.Euler(0, barnYaw, 0);
            Vector2 Off(float x, float z) { var v = beside * new Vector3(x, 0, z); return barn + new Vector2(v.x, v.z); }
            Place("112_ladder", Off(-3.2f, 3.9f), barnYaw + 180, pitch: -12, claim: false);
            if (!RiggedHorse(Off(5.4f, 2.6f), barnYaw - 70)) Place("006_horse", Off(5.4f, 2.6f), barnYaw - 70, Solid.Box);
            Place("081_trough_stone", Off(5.2f, -.6f), barnYaw, Solid.Box);
            Place("057_hay_bale", Off(-5.6f, 1.2f), barnYaw + 8, Solid.Box);
            Place("057_hay_bale", Off(-5.5f, -.2f), barnYaw - 6, Solid.Box);
            Place("057_hay_bale", Off(-5.5f, .6f), barnYaw + 90, Solid.Box, lift: .68f, claim: false);
            Place("130_number_sign", new Vector2(36.5f, -4.5f), 200, Solid.Box);

            // Wheat in rows south of the mill, stooks along the cut edge.
            var field = new Rect(37, -17, 16, 11);
            for (float x = field.xMin; x < field.xMax; x += 1.05f)
                for (float z = field.yMin; z < field.yMax; z += .95f)
                {
                    var p = new Vector2(x + (float)random.NextDouble() * .5f, z + (float)random.NextDouble() * .4f);
                    if (p.y - CoastalTrail.Shore(p.x) < 5) continue;
                    float far = Mathf.InverseLerp(field.yMax, field.yMin, p.y);
                    string id = far > .75f ? "055_wheat_far" : far > .5f ? "054_wheat_mid" : Wheat[random.Next(3)];
                    Place(id, p, Spin(), scale: .9f + (float)random.NextDouble() * .25f, claim: false);
                }
            Claim(field.center, 7.5f);
            for (int i = 0; i < 5; i++)
                Place("056_stook", new Vector2(field.xMin + 1.5f + i * 3.2f, field.yMax + 1.6f), Spin(), Solid.Box);
        }

        // ---------------------------------------------------------------- the harbour

        private void Harbour()
        {
            // Piers stand on piles at the waterline; boats ride at anchor offshore.
            Dock("023_dock_a", -6, 1.6f);
            Dock("024_dock_b", 11, 1.4f);
            Dock("025_landing_stage", -46, 1.75f);
            Place("026_boat_cog", new Vector2(-12, -41), 95, baseY: -2.6f);
            Place("027_boat_sloop", new Vector2(4, -40), 70, baseY: -2.2f);
            Place("028_boat_striped", new Vector2(-37, -38), 115, baseY: -2.4f);

            // Cargo waiting on the quay beside the landing route.
            var quay = new Vector2(-15, -19.5f);
            Place("108_barrel_a", quay, 0, Solid.Box);
            Place("109_barrel_b", quay + new Vector2(.9f, .3f), 40, Solid.Box);
            Place("113_crate", quay + new Vector2(-.6f, 1.2f), 15, Solid.Box);
            Place("113_crate", quay + new Vector2(-.6f, 1.2f), 40, lift: .7f, claim: false);
            Place("110_grain_sack", quay + new Vector2(1.6f, 1.4f), 70, Solid.Box);
            Place("080_trough_log", new Vector2(-28.5f, -16), 30, Solid.Box);
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector2(-54 + i * 7f + (float)random.NextDouble() * 3, 0);
                p.y = CoastalTrail.Shore(p.x) + 2.6f + (float)random.NextDouble() * 1.5f;
                if (CoastalTrail.DistanceToPath(p) < 3 || Mathf.Abs(p.x - CoastalTrail.CreekX(p.y)) < 3 || !Free(p, .8f)) continue;
                Place(i % 3 == 0 ? "067_slate_outcrop" : "050_reeds", p, Spin(), i % 3 == 0 ? Solid.Box : Solid.None, i % 3 == 0 ? .45f : 1.1f);
            }
        }

        /// <summary>
        /// A pier at <paramref name="x"/>, its front (the open deck on piles; the art's unfinished back is its sea side)
        /// facing the land, the front edge just off the waterline and the deck <paramref name="deck"/> m up the model a
        /// little above the water, so its piles stand in the sea.
        /// </summary>
        private void Dock(string id, float x, float deck)
        {
            const float sea = -.37f;
            float slope = (CoastalTrail.Shore(x + .5f) - CoastalTrail.Shore(x - .5f));
            float yaw = Mathf.Atan2(-slope, 1) * Mathf.Rad2Deg;
            var toLand = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
            // Walk out from the land until the ground is under water.
            var edge = new Vector2(x, CoastalTrail.Shore(x) + 8);
            for (int i = 0; i < 80 && CoastalTrail.Height(edge.x, edge.y) > sea - .25f; i++) edge -= toLand * .25f;
            var prefab = Load(id);
            if (prefab == null) return;
            var probe = UnityEngine.Object.Instantiate(prefab);
            var local = Size(id, probe);
            UnityEngine.Object.Destroy(probe);
            // The sea is opaque and takes no shadow, so anything standing high on its piles reads as hovering: keep the
            // deck low over the water.
            Place(id, edge - toLand * local.max.z, yaw, Solid.Box, baseY: sea + .4f - deck, claim: false);
        }

        /// <summary>A collision box in a model's own space (for shapes one bounding box would get wrong).</summary>
        private static void Collide(GameObject item, Vector3 centre, Vector3 size)
        {
            var part = new GameObject("Collision");
            part.transform.SetParent(item.transform, false);
            var box = part.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        // ---------------------------------------------------------------- the roofless hall

        private void HallRuin(Vector2 centre)
        {
            const float width = 14, depth = 10, wall = .6f, high = 3.3f;
            float floor = 0;
            for (float x = -width / 2; x <= width / 2; x += 1) for (float z = -depth / 2; z <= depth / 2; z += 1)
                floor = Mathf.Max(floor, CoastalTrail.Height(centre.x + x, centre.y + z));
            floor += .12f;
            var timber = trail.Surface(Palette.Hex("#6F4C32"));
            Vector3 At(float x, float y, float z) => new Vector3(centre.x + x, floor + y, centre.y + z);
            // The plain boxes are the collision; what shows is coursed stone and flagstones.
            var hidden = trail.Surface(Color.grey);
            void Collision(string name, Vector3 at, Vector3 size) => trail.Box(name, at, size, hidden).GetComponent<Renderer>().enabled = false;
            var masonry = new Masonry(new System.Random(30));
            Collision("Hall floor", At(0, -.6f, 0), new Vector3(width, 1.2f, depth));
            masonry.Paving(At(0, 0, 0), width - wall, depth - wall, Masonry.Flags);
            masonry.Block(At(0, -.53f, 0), new Vector3(width + wall, .9f, depth + wall), 0, Masonry.Stones[3]); // the footing, dark in the joints
            Collision("Hall north wall", At(0, high / 2, depth / 2), new Vector3(width + wall, high, wall));
            Collision("Hall west wall", At(-width / 2, high / 2, 0), new Vector3(wall, high, depth));
            Collision("Hall east wall", At(width / 2, high / 2, 0), new Vector3(wall, high, depth));
            // Hung things are on the north wall (kept whole) and low on the side walls; the gable end has fallen most.
            masonry.Wall(At(-width / 2 - wall / 2, 0, depth / 2), At(width / 2 + wall / 2, 0, depth / 2), high, wall, 0);
            masonry.Wall(At(-width / 2, 0, -depth / 2 + wall / 2), At(-width / 2, 0, depth / 2 - wall / 2), high, wall, .22f);
            masonry.Wall(At(width / 2, 0, depth / 2 - wall / 2), At(width / 2, 0, -depth / 2 + wall / 2), high, wall, .22f);
            const float door = 3.2f;
            float half = (width - door) / 2;
            Collision("Hall south wall", At(-(door + half) / 2, high / 2, -depth / 2), new Vector3(half + wall / 2, high, wall));
            Collision("Hall south wall", At((door + half) / 2, high / 2, -depth / 2), new Vector3(half + wall / 2, high, wall));
            masonry.Wall(At(-width / 2 - wall / 2, 0, -depth / 2), At(-door / 2, 0, -depth / 2), high, wall, .38f);
            masonry.Wall(At(door / 2, 0, -depth / 2), At(width / 2 + wall / 2, 0, -depth / 2), high, wall, .38f);
            trail.Box("Hall beam", At(0, high - .15f, 0), new Vector3(.32f, .3f, depth), timber);
            // Steps up from the ground to the threshold, each within the knight's stride.
            float outside = CoastalTrail.Height(centre.x, centre.y - depth / 2 - 2.5f);
            int steps = Mathf.CeilToInt(Mathf.Max(0, floor - outside) / .24f);
            for (int i = 0; i < steps; i++)
            {
                float top = floor - (floor - outside) * i / steps;
                var at = new Vector3(centre.x, top - .6f, centre.y - depth / 2 - wall / 2 - .45f * (i + .5f));
                Collision("Hall step", at, new Vector3(door, 1.2f, .45f));
                masonry.Block(at, new Vector3(door, 1.2f, .45f), 0, Masonry.Flags[i % Masonry.Flags.Length]);
            }
            masonry.Build("Hall stonework", root);
            Claim(centre, 8.6f);

            Vector2 P(float x, float z) => centre + new Vector2(x, z);
            float inside = depth / 2 - wall / 2;
            // The great doors stand in the gateway, one leaf shut (on the door's +x side) and one swung in.
            var doors = Place("016_hall_door", P(0, -depth / 2 - .2f), 180, baseY: floor - .05f, claim: false);
            if (doors != null)
            {
                Collide(doors, new Vector3(.88f, 1.5f, 0), new Vector3(1.85f, 3f, 1.1f));
                Collide(doors, new Vector3(-1.58f, 1.5f, 0), new Vector3(.45f, 3f, 1.1f));
            }
            // Against the north wall: hearth, tapestry, banners, trophies.
            Place("107_hearth", P(0, inside - .9f), 180, Solid.Box, baseY: floor, claim: false);
            Place("121_tapestry", P(-3.6f, inside - .2f), 180, baseY: floor + 1.3f, claim: false);
            Place("121_tapestry", P(3.6f, inside - .2f), 180, baseY: floor + 1.3f, claim: false);
            Place("114_antler_trophy", P(0, inside - .25f), 180, baseY: floor + 2.55f, claim: false);
            Place("122_wall_banner", P(-6.2f, inside - .45f), 180, baseY: floor + .9f, claim: false);
            Place("122_wall_banner", P(6.2f, inside - .45f), 180, baseY: floor + .9f, claim: false);
            // West wall: books and the dresser; east wall: the shields, a shelf and a bed in the corner.
            float west = -width / 2 + wall / 2, east = width / 2 - wall / 2;
            Place("106_bookshelf", P(west + .75f, 2.0f), 90, Solid.Box, baseY: floor, claim: false);
            Place("104_dresser", P(west + .75f, -.4f), 90, Solid.Box, baseY: floor, claim: false);
            Place("105_shelf", P(west + .35f, -2.6f), 90, baseY: floor + 1.45f, claim: false);
            Place("120_crossed_shields", P(east - .2f, .6f), -90, baseY: floor + 1.6f, claim: false);
            Place("097_bed", P(east - 1.0f, 3.2f), -90, Solid.Box, baseY: floor, claim: false);
            Place("098_cottage_table", P(east - .8f, -1.6f), -90, Solid.Box, baseY: floor, claim: false);
            Place("119_candles", P(east - .8f, -1.6f), 0, baseY: floor + .75f, claim: false);
            Place("102_chair", P(east - 1.9f, -1.6f), 90, Solid.Box, baseY: floor, claim: false);
            // The long table under the candle wheel.
            Place("099_long_table", P(0, 0), 0, Solid.Box, baseY: floor, claim: false);
            Place("101_hall_bench", P(0, -1.1f), 0, Solid.Box, baseY: floor, claim: false);
            Place("100_bench", P(-.5f, 1.1f), 180, Solid.Box, baseY: floor, claim: false);
            Place("117_table_plant", P(.6f, 0), 0, baseY: floor + .8f, claim: false);
            Place("119_candles", P(-.7f, .1f), 30, baseY: floor + .8f, claim: false);
            Place("115_candle_wheel", P(0, 0), 0, baseY: floor + 1.95f, claim: false);
            // By the door: barrels, a crate, a stool and a potted plant; the armour stand keeps watch.
            Place("108_barrel_a", P(-5.6f, -3.9f), 0, Solid.Box, baseY: floor, claim: false);
            Place("109_barrel_b", P(-4.7f, -4.0f), 70, Solid.Box, baseY: floor, claim: false);
            Place("113_crate", P(5.6f, -3.9f), 10, Solid.Box, baseY: floor, claim: false);
            Place("103_stool", P(-3.8f, -3.0f), 45, baseY: floor, claim: false);
            Place("116_potted_plant", P(2.2f, -4.1f), 0, Solid.Box, baseY: floor, claim: false);
            Place("118_armour_stand", P(4.2f, 3.9f), 180, Solid.Box, baseY: floor, claim: false);
        }

        // ---------------------------------------------------------------- the training yard

        private void TrainingYard(Vector2 at)
        {
            Place("126_dummy_a", at + new Vector2(-2.5f, 0), 160, Solid.Box);
            Place("127_dummy_b", at + new Vector2(1.5f, .4f), 200, Solid.Box);
            Place("124_sword_a", at + new Vector2(-1.4f, -1.4f), 30, lift: -.12f, roll: 8, claim: false);
            Place("125_shield_a", at + new Vector2(2.6f, -.4f), 200, lift: -.05f, pitch: -14, claim: false);
            Place("118_armour_stand", at + new Vector2(5.2f, 1.5f), 210, Solid.Box);
            // The helms on show on a small table (slightly small so four fit).
            var table = at + new Vector2(-5.6f, -.6f);
            var placed = Place("098_cottage_table", table, 170, Solid.Box);
            float top = placed != null ? placed.transform.localPosition.y + .75f : CoastalTrail.Height(table.x, table.y) + .75f;
            Place("002_helm_great", table + new Vector2(-.2f, .18f), 170, baseY: top, scale: .85f, claim: false);
            Place("003_helm_armet", table + new Vector2(.2f, .18f), 160, baseY: top, scale: .85f, claim: false);
            Place("004_helm_bascinet", table + new Vector2(-.2f, -.2f), 190, baseY: top, scale: .85f, claim: false);
            Place("005_helm_crowned", table + new Vector2(.2f, -.2f), 175, baseY: top, scale: .85f, claim: false);
            Place("076_stakes", at + new Vector2(-1, 3.5f), 90);
        }

        // ---------------------------------------------------------------- the sheep pasture

        private void Pasture(Vector2 centre)
        {
            const float halfX = 7.5f, halfZ = 5;
            // Posts every 2.4 m round the pen with a rail between each pair; the gate faces the village.
            var corners = new[] { new Vector2(-halfX, -halfZ), new Vector2(halfX, -halfZ), new Vector2(halfX, halfZ), new Vector2(-halfX, halfZ) };
            for (int side = 0; side < 4; side++)
            {
                Vector2 a = corners[side], b = corners[(side + 1) % 4];
                int spans = Mathf.RoundToInt((b - a).magnitude / 2.4f);
                for (int i = 0; i < spans; i++)
                {
                    Vector2 p = centre + Vector2.Lerp(a, b, i / (float)spans), q = centre + Vector2.Lerp(a, b, (i + 1) / (float)spans);
                    Place("077_fence_post", p, Facing(p, centre), Solid.Box, scale: .85f, claim: false);
                    var mid = (p + q) / 2;
                    float railYaw = Facing(p, q) - 90;
                    if (side == 0 && i == spans / 2) Place("079_gate", mid, railYaw, Solid.Box, claim: false);
                    else Place("078_fence_rail", mid, railYaw, Solid.Box, claim: false);
                }
            }
            Claim(centre, 9);
            for (int i = 0; i < 7; i++)
            {
                var p = centre + new Vector2(((float)random.NextDouble() * 2 - 1) * (halfX - 1.5f), ((float)random.NextDouble() * 2 - 1) * (halfZ - 1.5f));
                var sheep = Place("007_sheep", p, Spin(), Solid.Box, scale: .9f + (float)random.NextDouble() * .2f, claim: false);
                if (sheep != null) sheep.AddComponent<Graze>().Begin(random.Next());
            }
            Place("080_trough_log", centre + new Vector2(halfX - 1.8f, halfZ - 1.4f), 90, Solid.Box, claim: false);
        }

        // ---------------------------------------------------------------- the creek and its bridges

        private void Creek()
        {
            // Deck heights along each span, measured on the models (metres along x, metres up), and the deck's width.
            Bridge("029_bridge_a", 22, 1.5f, (-3.0f, .75f), (-1.8f, 1.45f), (-.9f, 1.78f), (0, 1.83f), (.9f, 1.8f), (1.8f, 1.5f), (3.0f, 1.3f));
            Bridge("030_bridge_b", 38, 1.6f, (-2.5f, .82f), (0, .88f), (2.5f, .98f));
            Bridge("031_road_bridge", 6, 1.1f, (-1.5f, .45f), (-.8f, .68f), (-.2f, .95f), (.3f, 1.0f), (.8f, .76f), (1.5f, .5f));
            Scatter(new[] { "050_reeds" }, 26, new Vector2(-40, -16), new Vector2(-26, 50), .9f,
                where: p => Mathf.Abs(p.x - CoastalTrail.CreekX(p.y)) < 4.2f, claim: false);
        }

        private void Bridge(string id, float z, float width, params (float along, float up)[] deck)
        {
            float x = CoastalTrail.CreekX(z);
            float slope = 3.5f * .09f * Mathf.Cos(z * .09f);
            float yaw = Mathf.Atan(slope) * Mathf.Rad2Deg;
            // Rest the ends on the banks, either side of the water.
            float bank = Mathf.Min(CoastalTrail.Height(x - 3, z), CoastalTrail.Height(x + 3, z));
            var bridge = Place(id, new Vector2(x, z), yaw, Solid.None, baseY: bank - .12f);
            if (bridge == null) return;
            // Ramps from the banks onto each end, no steeper than the knight can climb.
            var points = new List<(float along, float up)>(deck);
            foreach (int end in new[] { 0, deck.Length - 1 })
            {
                var (along, up) = deck[end];
                float side = Mathf.Sign(along);
                float run = 1.2f;
                Vector3 ground = Vector3.zero;
                for (; run < 4; run += .2f)
                {
                    var world = bridge.transform.TransformPoint(new Vector3(along + side * run, 0, 0));
                    ground = bridge.transform.InverseTransformPoint(new Vector3(world.x, CoastalTrail.Height(world.x, world.z), world.z));
                    if (Mathf.Abs(up - ground.y) / run < .5f) break;
                }
                points.Insert(end == 0 ? 0 : points.Count, (along + side * run, ground.y - .05f));
            }
            for (int i = 1; i < points.Count; i++)
            {
                var (a, ay) = points[i - 1];
                var (b, by) = points[i];
                var part = new GameObject("Walkway");
                part.transform.SetParent(bridge.transform, false);
                const float thick = .3f;
                float angle = Mathf.Atan2(by - ay, b - a);
                part.transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
                part.transform.localPosition = new Vector3((a + b) / 2, (ay + by) / 2, 0) + part.transform.localRotation * (Vector3.down * thick / 2);
                part.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt((b - a) * (b - a) + (by - ay) * (by - ay)) + .04f, thick, width);
            }
        }

        // ---------------------------------------------------------------- woods, rocks and meadows

        private void Woodcutter(Vector2 at)
        {
            Place("073_log_pile", at, 20, Solid.Box);
            Place("072_axe_stump", at + new Vector2(3.2f, -1.2f), 140, Solid.Box);
            Place("074_log", at + new Vector2(-1.2f, -3.2f), 70, Solid.Box);
            Place("075_wood_chips", at + new Vector2(3.6f, .3f), 10, claim: false);
            Place("070_stump_a", at + new Vector2(-3.4f, 1.8f), 0, Solid.Box);
            Place("071_stump_b", at + new Vector2(1.4f, 3.6f), 80, Solid.Box);
            Place("008_robber", at + new Vector2(7.5f, 9.5f), 110, Solid.Box); // the robber watches from the trees
        }

        private void Quarry()
        {
            var mine = new Vector2(27, 39);
            Place("022_mine", mine, Facing(mine, new Vector2(30, 23)), Solid.Box);
            Place("065_ore_face", mine + new Vector2(5.4f, -.6f), 200, Solid.Box);
            Place("066_shoulder_ledge", new Vector2(31.5f, 47), 160, Solid.Box);
            Place("062_crag_a", new Vector2(64, 52), 30, Solid.Box);
            Place("063_crag_b", new Vector2(22, 54), 200, Solid.Box);
            Place("064_crag_c", new Vector2(68, 14), 120, Solid.Box);
            Place("062_crag_a", new Vector2(-48, 58), 260, Solid.Box, scale: .8f);
            Scatter(Boulders, 16, new Vector2(-50, -10), new Vector2(72, 66), 3.2f, Solid.Box, .3f);
        }

        private void Forest()
        {
            // West of the creek a wood; elsewhere single trees, saplings and shrubs between the fields.
            Scatter(Trees, 34, new Vector2(-54, -14), new Vector2(-37, 66), 3.4f, Solid.Trunk, .18f);
            Scatter(Trees, 22, new Vector2(-24, 14), new Vector2(72, 66), 4.5f, Solid.Trunk, .18f,
                where: p => CoastalTrail.Height(p.x, p.y) < 6.5f);
            Scatter(new[] { "038_sapling" }, 14, new Vector2(-54, -14), new Vector2(72, 66), 2f, Solid.None, .2f);
            Scatter(Shrubs, 46, new Vector2(-54, -18), new Vector2(72, 66), 1.4f, Solid.None, .25f);
            Scatter(new[] { "048_mushrooms_red", "049_mushrooms_brown" }, 18, new Vector2(-54, -10), new Vector2(-37, 66), .6f, claim: false);
            Scatter(new[] { "070_stump_a", "071_stump_b" }, 8, new Vector2(-54, -10), new Vector2(-37, 66), 1.5f, Solid.Box);
            // Blossom trees from the original walk stay among the new ones (no new art for them yet).
            for (int i = 0, placed = 0; i < 200 && placed < 6; i++)
            {
                var p = Random(new Vector2(-24, -14), new Vector2(40, 30));
                if (!OpenLand(p, 1.5f) || !Free(p, 3.5f)) continue;
                var trunk = trail.Model("BlossomTree", p, Spin(), .75f).AddComponent<CapsuleCollider>();
                trunk.radius = .36f;
                trunk.height = 3.7f;
                trunk.center = Vector3.up * 1.85f;
                Claim(p, 3.5f);
                placed++;
            }
        }

        private void Meadow()
        {
            Scatter(Grass, 360, new Vector2(-54, -18), new Vector2(72, 66), .55f, jitter: .3f);
            Scatter(Flowers, 220, new Vector2(-50, -16), new Vector2(70, 60), .5f, jitter: .25f);
        }
        /// <summary>
        /// Dressed stone in one vertex-coloured mesh (the coast shader paints by vertex colour, like the art): coursed
        /// walls with staggered joints and a broken top, flagstone floors and single blocks.
        /// </summary>
        private sealed class Masonry
        {
            public static readonly Color[] Stones = { Linear("#A39A8A"), Linear("#968C7C"), Linear("#B1A895"), Linear("#8C8273"), Linear("#9F927F"), Linear("#AAA290") };
            public static readonly Color[] Flags = { Linear("#8B8274"), Linear("#968D7D"), Linear("#7F776A"), Linear("#9A9180") };
            private static readonly Color Moss = Linear("#6E7656");
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color> colours = new List<Color>();
            private readonly List<int> triangles = new List<int>();
            private readonly System.Random random;

            public Masonry(System.Random random) => this.random = random;

            private static Color Linear(string hex) => Palette.Hex(hex).linear;
            private float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

            public void Block(Vector3 centre, Vector3 size, float yaw, Color colour)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                Vector3 half = size / 2;
                for (int axis = 0; axis < 3; axis++)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 normal = Vector3.zero, u = Vector3.zero, w = Vector3.zero;
                        normal[axis] = sign;
                        u[(axis + 1) % 3] = half[(axis + 1) % 3];
                        w[(axis + 2) % 3] = half[(axis + 2) % 3];
                        Vector3 middle = Vector3.Scale(normal, half);
                        var corners = new[] { middle - u - w, middle - u + w, middle + u + w, middle + u - w };
                        int first = vertices.Count;
                        // Tops catch a little more light, as worn stone does.
                        Color shade = axis == 1 && sign > 0 ? Color.Lerp(colour, Color.white, .06f) : colour;
                        foreach (var corner in corners)
                        {
                            vertices.Add(centre + turn * corner);
                            normals.Add(turn * normal);
                            colours.Add(shade);
                        }
                        bool facing = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), normal) > 0;
                        triangles.AddRange(facing ? new[] { first, first + 1, first + 2, first, first + 2, first + 3 }
                                                  : new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
                    }
            }

            /// <summary>A wall from <paramref name="a"/> to <paramref name="b"/> (both at its foot). <paramref name="ruin"/> is
            /// how much of its height has fallen at worst; the ends stay whole, as corners and jambs do.</summary>
            public void Wall(Vector3 a, Vector3 b, float high, float thick, float ruin)
            {
                Vector3 run = b - a;
                run.y = 0;
                float length = run.magnitude;
                Vector3 along = run / length;
                float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
                const float course = .41f;
                int courses = Mathf.CeilToInt(high / course);
                float seed = Range(0, 100);
                for (int k = 0; k < courses; k++)
                {
                    float bottom = k * course, height = Mathf.Min(course, high - bottom);
                    float at = k % 2 == 0 ? 0 : -Range(.25f, .5f);
                    while (at < length)
                    {
                        float stone = Range(.55f, 1.05f);
                        float from = Mathf.Max(at, 0), to = Mathf.Min(at + stone, length);
                        at += stone;
                        if (to - from < .12f) continue;
                        float middle = (from + to) / 2;
                        float whole = Mathf.SmoothStep(0, 1, Mathf.Min(middle, length - middle) / 1.6f);
                        float top = high * (1 - ruin * whole * Mathf.PerlinNoise(seed + middle * .3f, seed));
                        if (bottom + height * .5f > top) continue;
                        var colour = Stones[random.Next(Stones.Length)] * Range(.93f, 1.05f);
                        if (k == 0) colour = Color.Lerp(colour, Moss, Range(.15f, .4f));
                        colour.a = 1;
                        Block(a + along * middle + Vector3.up * (bottom + height / 2),
                            new Vector3(thick + Range(-.04f, .04f), height - .015f, to - from - .02f), yaw, colour);
                    }
                }
            }

            /// <summary>Flagstones, their tops at <paramref name="centre"/>'s height.</summary>
            public void Paving(Vector3 centre, float width, float depth, Color[] palette)
            {
                for (float z = -depth / 2; z < depth / 2 - .05f; z += .9f)
                {
                    float x = -width / 2 - Range(0, .5f);
                    while (x < width / 2)
                    {
                        float slab = Range(.7f, 1.3f);
                        float from = Mathf.Max(x, -width / 2), to = Mathf.Min(x + slab, width / 2);
                        x += slab;
                        if (to - from < .1f) continue;
                        float back = Mathf.Min(z + .9f, depth / 2);
                        float rise = Range(-.012f, .012f);
                        var colour = palette[random.Next(palette.Length)] * Range(.94f, 1.06f);
                        colour.a = 1;
                        Block(centre + new Vector3((from + to) / 2, -.07f + rise, (z + back) / 2),
                            new Vector3(to - from - .025f, .14f, back - z - .025f), 0, colour);
                    }
                }
            }

            public GameObject Build(string name, Transform parent)
            {
                var mesh = new Mesh { name = name };
                if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colours);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                item.transform.SetParent(parent, false);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                item.GetComponent<MeshRenderer>().sharedMaterial = shared ??= new Material(Shader.Find("Catnight/Coast Vertex"));
                return item;
            }

            private static Material shared;
        }
    }
}
