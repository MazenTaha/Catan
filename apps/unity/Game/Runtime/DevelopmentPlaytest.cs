#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Catnight
{
    /// <summary>
    /// A player's-eye check of the coastal walk (run with -catnightPlaytest): screenshots from the follow camera at
    /// each place, every solid model walked into from open ground, both routes walked end to end, the bridges and
    /// the hall's steps crossed, and a list of the larger models the knight walks through. Findings are written to
    /// playtest.json; nothing here fails the smoke run, it is for reading.
    /// </summary>
    internal static class DevelopmentPlaytest
    {
        private const float Dt = 1f / 60f;
        private const int Player = 2;
        private const float SeaLevel = -.37f;

        public static IEnumerator Run(CoastalTrail coast, string output, Func<string, IEnumerator> capture)
        {
            var walker = coast.Walker;
            var report = new JObject();

            // ---- how each place looks from behind the knight
            var shots = new JArray();
            foreach (var (name, stand, target) in Places())
            {
                Vector3 at = Stand(stand);
                walker.ResetPosition(at);
                Vector3 look = target - at;
                float heading = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                float pitch = Mathf.Clamp(-Mathf.Atan2(look.y - 1.5f, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg + 6, -10, 35);
                walker.Face(heading, pitch);
                for (int i = 0; i < 45; i++) { walker.Step(Vector3.zero, false, false, Dt); yield return null; }
                yield return capture("play-" + name);
                shots.Add(name);
            }
            report["shots"] = shots;

            // ---- both routes, start to end, running
            var routes = new JObject();
            foreach (var (name, route) in new[] { ("lookout", CoastalTrail.VillageToLookout), ("landing", CoastalTrail.VillageToLanding) })
            {
                walker.ResetPosition(CoastalTrail.Ground(route[0], .06f));
                var stuck = new JArray();
                int reached = 0;
                for (int i = 1; i < route.Length; i++)
                {
                    int frames = 0;
                    Vector3 last = walker.transform.position;
                    while (Flat(walker.transform.position, route[i]) > .8f && frames < 60 * 30)
                    {
                        Vector2 d = (route[i] - Flat(walker.transform.position)).normalized;
                        walker.Step(new Vector3(d.x, 0, d.y), true, false, Dt);
                        if (++frames % 60 == 0)
                        {
                            if (Vector3.Distance(last, walker.transform.position) < .5f)
                            {
                                stuck.Add($"stuck at {Describe(walker.transform.position)} heading for {route[i]}: {Near(walker.transform.position)}");
                                break;
                            }
                            last = walker.transform.position;
                            yield return null;
                        }
                    }
                    if (Flat(walker.transform.position, route[i]) <= .8f) reached++;
                    else { walker.ResetPosition(CoastalTrail.Ground(route[i], .06f)); }
                }
                routes[name] = new JObject { ["waypoints"] = route.Length - 1, ["reached"] = reached, ["stuck"] = stuck };
            }
            report["routes"] = routes;

            // ---- across each bridge, and up the hall's steps into the hall
            var crossings = new JObject();
            foreach (var z in new[] { 6f, 22f, 38f })
            {
                float creek = CoastalTrail.CreekX(z);
                walker.ResetPosition(CoastalTrail.Ground(new Vector2(creek + 6, z), .06f));
                float lowest = float.PositiveInfinity;
                for (int i = 0; i < 60 * 8 && walker.transform.position.x > creek - 6; i++)
                {
                    walker.Step(Vector3.left, false, false, Dt);
                    if (Mathf.Abs(walker.transform.position.x - creek) < .8f)
                        lowest = Mathf.Min(lowest, walker.transform.position.y - CoastalTrail.Height(walker.transform.position.x, walker.transform.position.z));
                    if (i % 30 == 0) yield return null;
                }
                bool across = walker.transform.position.x < creek - 4;
                crossings["bridge at z " + z] = across ? (lowest < .15f ? $"crossed, but down in the creek ({lowest:F2} m)" : $"crossed on the deck (at least {lowest:F2} m above the creek bed)") : "did not get across: stopped at " + Describe(walker.transform.position) + " " + Near(walker.transform.position);
            }
            {
                var hall = new Vector2(-17, 30);
                // Through the open leaf's half of the gateway (the shut leaf is on the doors' +x side, world -x).
                walker.ResetPosition(CoastalTrail.Ground(hall + new Vector2(.7f, -12), .06f));
                for (int i = 0; i < 60 * 7 && walker.transform.position.z < hall.y - 2; i++)
                {
                    walker.Step(Vector3.forward, false, false, Dt);
                    if (i % 30 == 0) yield return null;
                }
                crossings["hall doorway"] = walker.transform.position.z >= hall.y - 2.2f
                    ? $"walked in, standing {walker.transform.position.y - CoastalTrail.Height(hall.x, hall.y):F2} m above the ground outside"
                    : "blocked at " + Describe(walker.transform.position) + " " + Near(walker.transform.position);
                // The great doors stand in the gateway: say whether the knight passed through them.
                walker.ResetPosition(CoastalTrail.Ground(hall + new Vector2(-.9f, -12), .06f));
                for (int i = 0; i < 60 * 7; i++) { walker.Step(Vector3.forward, false, false, Dt); if (i % 30 == 0) yield return null; }
                crossings["hall shut leaf"] = walker.transform.position.z < hall.y - 4.6f ? "blocked by the shut leaf" : "walked through the shut leaf";
            }
            report["crossings"] = crossings;

            // ---- things in the sea: their lowest point against the water and the sea bed under them
            var sea = new JArray();
            foreach (Transform item in coast.transform)
            {
                if (!(item.name.Contains("dock") || item.name.Contains("landing_stage") || item.name.Contains("boat"))) continue;
                var renderers = item.GetComponentsInChildren<Renderer>();
                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                sea.Add($"{item.name} at {Describe(item.position)}: base {item.position.y:F2}, lowest {b.min.y:F2}, top {b.max.y:F2}, " +
                    $"sea bed {CoastalTrail.Height(b.center.x, b.center.z):F2} (front {CoastalTrail.Height(b.center.x, b.max.z):F2}), water {SeaLevel:F2}");
            }
            var water = coast.transform.Cast<Transform>().Where(x => x.name.ToLowerInvariant().Contains("water") || x.name.ToLowerInvariant().Contains("sea"))
                .Select(x => $"{x.name} y {x.position.y:F2} scale {x.lossyScale}").ToArray();
            sea.Add("water objects: " + string.Join("; ", water));
            report["sea"] = sea;

            // ---- walk into every solid model from open ground
            var solids = new JArray();
            var results = new Dictionary<string, int>();
            foreach (Transform item in coast.transform)
            {
                var collider = item.GetComponent<Collider>();
                if (collider == null || collider is MeshCollider || item.GetComponent<CoastWalker>() != null) continue;
                if (!(char.IsDigit(item.name[0]) || item.name == "BlossomTree")) continue;
                var bounds = collider.bounds;
                Vector2 centre = Flat(bounds.center);
                float reach = Mathf.Max(bounds.extents.x, bounds.extents.z);
                string outcome = "no open ground round it to start from";
                for (int a = 0; a < 8; a++)
                {
                    float angle = a * 45 * Mathf.Deg2Rad;
                    var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    Vector2 from = centre + dir * (reach + 1.1f);
                    Vector3 start = CoastalTrail.Ground(from, .06f);
                    if (start.y < SeaLevel + .1f || Physics.CheckCapsule(start + Vector3.up * .4f, start + Vector3.up * 1.5f, .32f, ~(1 << Player), QueryTriggerInteraction.Ignore))
                        continue;
                    walker.ResetPosition(start);
                    int frames = Mathf.CeilToInt((reach * 2 + 2.6f) / CoastWalker.RunningSpeed * 60) + 20;
                    // How far into the collider the knight's body ever got (a capsule of radius .29 that touches it is 0).
                    float deepest = 0, highest = 0;
                    for (int i = 0; i < frames; i++)
                    {
                        walker.Step(new Vector3(-dir.x, 0, -dir.y), true, false, Dt);
                        Vector3 p = walker.transform.position;
                        foreach (float h in new[] { .45f, .9f, 1.4f })
                        {
                            Vector3 q = p + Vector3.up * h;
                            deepest = Mathf.Max(deepest, .29f - Vector3.Distance(collider.ClosestPoint(q), q));
                        }
                        highest = Mathf.Max(highest, p.y - CoastalTrail.Height(p.x, p.z));
                    }
                    float past = Vector2.Dot(Flat(walker.transform.position) - centre, dir);
                    outcome = deepest > .14f ? "walked into it"
                        : highest > .45f ? "climbed onto it"
                        : past < 0 ? "slid round it"
                        : "blocked";
                    break;
                }
                results[outcome] = results.TryGetValue(outcome, out int n) ? n + 1 : 1;
                if (outcome != "blocked" && outcome != "slid round it")
                    solids.Add($"{item.name} at {Describe(bounds.center)}: {outcome}");
                yield return null;
            }
            report["solid models"] = JObject.FromObject(results);
            report["solid model problems"] = solids;

            // ---- larger models the knight passes through (no collider at all)
            var open = new JArray();
            foreach (Transform item in coast.transform)
            {
                if (!char.IsDigit(item.name[0]) || item.GetComponentInChildren<Collider>() != null) continue;
                var renderers = item.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;
                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                if (b.size.y < .7f || Mathf.Max(b.size.x, b.size.z) < .5f) continue;
                if (b.min.y > CoastalTrail.Height(b.center.x, b.center.z) + 1.9f) continue; // overhead: banners, sails
                open.Add($"{item.name} {b.size.x:F1}×{b.size.y:F1}×{b.size.z:F1} m at {Describe(b.center)}");
            }
            report["no collider, knight-sized or bigger"] = new JArray(open.Select(x => (string)x).GroupBy(x => x.Split(' ')[0])
                .Select(g => g.Count() == 1 ? g.First() : $"{g.Key} ×{g.Count()} (e.g. {g.First().Substring(g.Key.Length + 1)})"));

            File.WriteAllText(Path.Combine(output, "playtest.json"), report.ToString());
            walker.ResetPosition(coast.VillageStart);
        }

        /// <summary>Where to stand and what to look at for each place, as a player would arrive there.</summary>
        private static IEnumerable<(string, Vector2, Vector3)> Places()
        {
            Vector3 At(float x, float z, float up = 1.5f) => CoastalTrail.Ground(new Vector2(x, z), up);
            yield return ("start", new Vector2(-20, -7), At(-6, 4));
            yield return ("square", new Vector2(-6.5f, 2.5f), At(-1.5f, -2.5f, 1.6f));
            yield return ("cottage-a", new Vector2(-17.5f, -6), At(-24, -13, 2.2f));
            yield return ("cottage-b", new Vector2(-9, 1.5f), At(-15, 7, 2.2f));
            yield return ("cottage-c", new Vector2(-5, -5), At(2, -9, 2.2f));
            yield return ("hall-a", new Vector2(12, 13), At(5, 23, 3));
            yield return ("hall-b", new Vector2(13, 11), At(22, 3, 3));
            yield return ("hall-c", new Vector2(30, 21), At(36, 9, 3));
            yield return ("kiln", new Vector2(10, 9), At(17, -9, 1.5f));
            yield return ("barn-horse", new Vector2(39, -1), At(31, -7, 1.6f));
            yield return ("windmill", new Vector2(37, -6), At(47, 2, 5));
            yield return ("wheat", new Vector2(42, -4), At(45, -12, .6f));
            yield return ("quay", new Vector2(-8, -14), At(-15, -19.5f, .8f));
            yield return ("pier", new Vector2(-8, -21), At(-6, -30, .2f));
            yield return ("landing", new Vector2(-22, -26), At(-40, -30, .2f));
            yield return ("hall-ruin", new Vector2(-17, 17), At(-17, 30, 1.8f));
            yield return ("hall-inside", new Vector2(-17, 26.5f), At(-17, 34, 1.4f));
            yield return ("training", new Vector2(-15, 10), At(-22, 15, 1));
            yield return ("helms", new Vector2(-24.6f, 11.8f), At(-24.6f, 14.4f, .8f));
            yield return ("pasture", new Vector2(4, 26.5f), At(4, 36, .6f));
            yield return ("bridge", new Vector2(CoastalTrail.CreekX(22) + 7, 19), At(CoastalTrail.CreekX(22), 22, .5f));
            yield return ("woodcutter", new Vector2(-43, 13), At(-46, 7, .6f));
            yield return ("mine", new Vector2(26, 30), At(27, 39, 2.5f));
            yield return ("lookout", new Vector2(37, 39), At(0, 0, 0));
            yield return ("dock", new Vector2(-6, -18), At(-6, -30, 0));
        }

        /// <summary>The ground at a point, nudged clear of anything solid so the knight is not spawned inside it.</summary>
        private static Vector3 Stand(Vector2 at)
        {
            for (int ring = 0; ring < 6; ring++)
                for (int a = 0; a < (ring == 0 ? 1 : 8); a++)
                {
                    float angle = a * 45 * Mathf.Deg2Rad;
                    var p = CoastalTrail.Ground(at + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * ring * .7f, .06f);
                    if (!Physics.CheckCapsule(p + Vector3.up * .4f, p + Vector3.up * 1.5f, .32f, ~(1 << Player), QueryTriggerInteraction.Ignore))
                        return p;
                }
            return CoastalTrail.Ground(at, .06f);
        }

        private static Transform Top(Transform t)
        {
            while (t.parent != null && t.parent.GetComponent<CoastalTrail>() == null) t = t.parent;
            return t;
        }

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        private static float Flat(Vector3 p, Vector2 q) => Vector2.Distance(Flat(p), q);
        private static string Describe(Vector3 p) => $"({p.x:F1}, {p.z:F1})";

        private static string Near(Vector3 p)
        {
            var hits = Physics.OverlapSphere(p + Vector3.up * .9f, .9f, ~(1 << Player), QueryTriggerInteraction.Ignore)
                .Select(x => Top(x.transform).name)
                .Where(x => x != "Coastal ground").Distinct().ToArray();
            return hits.Length == 0 ? "(nothing solid nearby)" : "against " + string.Join(", ", hits);
        }
    }
}
#endif
