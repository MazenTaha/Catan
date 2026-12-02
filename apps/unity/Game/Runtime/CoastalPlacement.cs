using System;
using System.Collections.Generic;
using UnityEngine;

namespace Catnight
{
    public sealed partial class CoastalTrail
    {
        private enum SceneryKind { Building, Tree, Solid, Plant }
        private const float SceneryGap = .35f;
        private readonly List<(GameObject item, SceneryKind kind, Bounds visual, Bounds footprint)> scenery =
            new List<(GameObject, SceneryKind, Bounds, Bounds)>();

        internal int ProtectedBuildings { get; private set; }
        internal int CheckedTrees { get; private set; }
        internal int RejectedScenery { get; private set; }

        private static Bounds VisualBounds(GameObject item)
        {
            // BoardArt keeps the root mesh and removes its imported children at the end of the frame.
            if (item.GetComponent<MeshRenderer>() is MeshRenderer mesh) return mesh.bounds;
            var parts = item.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);
            return bounds;
        }

        private bool ApproveScenery(GameObject item, SceneryKind kind, float trunkRadius = 0, Vector2? plantedAt = null)
        {
            if (item == null) return false;
            Bounds visual = VisualBounds(item);
            Vector2 basePoint = plantedAt ?? new Vector2(item.transform.position.x, item.transform.position.z);
            Bounds footprint = kind == SceneryKind.Tree
                ? new Bounds(new Vector3(basePoint.x, visual.center.y, basePoint.y),
                    new Vector3(trunkRadius * 2, visual.size.y, trunkRadius * 2))
                : visual;
            if (!SpaceIsClear(kind, visual, footprint))
            {
                RejectedScenery++;
                item.SetActive(false);
                Destroy(item);
                return false;
            }

            scenery.Add((item, kind, visual, footprint));
            if (kind == SceneryKind.Building) ProtectedBuildings++;
            if (kind == SceneryKind.Tree) CheckedTrees++;
            return true;
        }

        private void RequireBuilding(GameObject item)
        {
            if (item == null) throw new InvalidOperationException("A protected coastal building is missing.");
            Bounds bounds = VisualBounds(item);
            string name = item.name + " at " + item.transform.position;
            if (!ApproveScenery(item, SceneryKind.Building))
                throw new InvalidOperationException(name + " overlaps protected scenery or a trail. Bounds: " + bounds);
        }

        private void SiteCottage(GameObject cottage, Vector2 plot)
        {
            // Keep the authored plot where possible. Larger roof variants may need a nearby setback.
            for (int ring = 0; ring <= 4; ring++)
            {
                int samples = ring == 0 ? 1 : 8;
                for (int sample = 0; sample < samples; sample++)
                {
                    float angle = sample * Mathf.PI / 4;
                    Vector2 position = plot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * 1.25f);
                    if (ShoreDistance(position.x, position.y) < 6) continue;
                    cottage.transform.position = Ground(position);
                    Bounds bounds = VisualBounds(cottage);
                    if (!SpaceIsClear(SceneryKind.Building, bounds, bounds)) continue;
                    RequireBuilding(cottage);
                    return;
                }
            }
            throw new InvalidOperationException("No clear cottage placement near plot " + plot + ".");
        }

        private bool SpaceIsClear(SceneryKind kind, Bounds visual, Bounds footprint)
        {
            if (BlocksTrail(kind, footprint)) return false;
            if (kind != SceneryKind.Plant && (BlocksHorseYard(footprint, VillageHorseYard) ||
                BlocksHorseYard(footprint, PastureHorseYard))) return false;
            foreach (var neighbour in scenery)
                if (Conflicts(kind, visual, footprint, neighbour.kind, neighbour.visual, neighbour.footprint))
                    return false;
            return true;
        }

        private static bool BlocksHorseYard(Bounds bounds, Vector2 yard)
        {
            float x = Mathf.Clamp(yard.x, bounds.min.x, bounds.max.x);
            float z = Mathf.Clamp(yard.y, bounds.min.z, bounds.max.z);
            return (yard - new Vector2(x, z)).sqrMagnitude < 2.15f * 2.15f;
        }

        private static bool Conflicts(SceneryKind aKind, Bounds a, Bounds aFoot, SceneryKind bKind, Bounds b, Bounds bFoot)
        {
            // Ground planting can sit under a canopy. Buildings and tall props need space around the entire crown.
            if (aKind == SceneryKind.Tree && bKind == SceneryKind.Plant) a = aFoot;
            if (bKind == SceneryKind.Tree && aKind == SceneryKind.Plant) b = bFoot;
            bool canopyAtBuilding = (aKind == SceneryKind.Tree && bKind == SceneryKind.Building) ||
                (bKind == SceneryKind.Tree && aKind == SceneryKind.Building);
            float gap = canopyAtBuilding ? .85f : aKind == SceneryKind.Plant || bKind == SceneryKind.Plant ? .12f : SceneryGap;
            a.Expand(new Vector3(gap * 2, .24f, gap * 2));
            return a.Intersects(b);
        }

        private static void SeatRock(GameObject rock)
        {
            Bounds bounds = VisualBounds(rock);
            float ground = Height(bounds.center.x, bounds.center.z);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    float edgeX = bounds.center.x + x * bounds.extents.x * .7f;
                    float edgeZ = bounds.center.z + z * bounds.extents.z * .7f;
                    ground = Mathf.Min(ground, Height(edgeX, edgeZ));
                }
            rock.transform.position += Vector3.up * Mathf.Min(0, ground - bounds.min.y - .06f);
        }

        private static bool BlocksTrail(SceneryKind kind, Bounds world)
        {
            float shoulder = kind == SceneryKind.Plant ? .9f : 1.18f;
            var flat = new Bounds(new Vector3(world.center.x, 0, world.center.z),
                new Vector3(world.size.x + shoulder * 2, 1, world.size.z + shoulder * 2));
            foreach (var route in Walkways)
                for (int i = 1; i < route.Length; i++)
                {
                    Vector3 start = new Vector3(route[i - 1].x, 0, route[i - 1].y);
                    Vector3 finish = new Vector3(route[i].x, 0, route[i].y);
                    Vector3 segment = finish - start;
                    if (flat.Contains(start) || flat.Contains(finish) ||
                        (flat.IntersectRay(new Ray(start, segment.normalized), out float distance) &&
                            distance >= 0 && distance <= segment.magnitude)) return true;
                }
            return false;
        }

        private bool ClearForGrass(Vector2 point)
        {
            const float clumpReach = .36f;
            foreach (var placed in scenery)
            {
                Bounds bounds = placed.footprint;
                if (point.x > bounds.min.x - clumpReach && point.x < bounds.max.x + clumpReach &&
                    point.y > bounds.min.z - clumpReach && point.y < bounds.max.z + clumpReach)
                    return false;
            }
            return true;
        }

        internal string FindSceneryConflict()
        {
            var liveBounds = new Bounds[scenery.Count];
            for (int i = 0; i < scenery.Count; i++) liveBounds[i] = VisualBounds(scenery[i].item);
            for (int i = 0; i < scenery.Count; i++)
            {
                var a = scenery[i];
                if (BlocksTrail(a.kind, a.footprint)) return a.item.name + " blocks a trail.";
                for (int j = i + 1; j < scenery.Count; j++)
                {
                    var b = scenery[j];
                    if (Conflicts(a.kind, liveBounds[i], a.footprint, b.kind, liveBounds[j], b.footprint))
                        return a.item.name + " overlaps " + b.item.name + ".";
                }
            }
            return null;
        }
    }
}
