using System;
using System.Linq;
using UnityEngine;

namespace Catnight
{
    internal sealed class CoastHorse : MonoBehaviour
    {
        private CoastGait gait;
        private BoxCollider parkedCollider;
        private Transform modelPivot, bitLeft, bitRight;
        private LineRenderer[] reins;
        private Material reinMaterial;
        private float terrainPitch;
        private Quaternion modelHeading;

        public bool Mounted { get; private set; }
        public Transform Seat { get; private set; }

        internal static Transform Bone(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(bone => bone.name == name)
            ?? throw new InvalidOperationException($"Missing {name} in {model.name}.");

        public void Initialize(Vector3 position, float yaw, Color coatTint)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var prefab = Resources.Load<GameObject>("Generated/Heroes/Horse/Horse");
            if (prefab == null) throw new InvalidOperationException("Stage the horse before opening the coast.");
            modelPivot = new GameObject("Horse slope").transform;
            modelPivot.SetParent(transform, false);
            var model = Instantiate(prefab, modelPivot, false);
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = skin.sharedMaterials;
                var properties = new MaterialPropertyBlock();
                properties.SetColor("_BaseColor", coatTint);
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i].name.StartsWith("Coat", StringComparison.Ordinal)) skin.SetPropertyBlock(properties, i);
            }
            gait = new CoastGait(model, "Horse", new[] { "Idle", "Walk", "Gallop" });
            Seat = Bone(model, "Seat");
            bitLeft = Bone(model, "BitL");
            bitRight = Bone(model, "BitR");
            Vector3 front = modelPivot.InverseTransformDirection(Bone(model, "Forward").position - Seat.position);
            modelHeading = Quaternion.Euler(0, -Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg, 0);
            modelPivot.localRotation = modelHeading;
            parkedCollider = gameObject.AddComponent<BoxCollider>();
            parkedCollider.center = new Vector3(0, .85f, .04f);
            parkedCollider.size = new Vector3(.78f, 1.65f, 2.28f);
            reinMaterial = new Material(Resources.Load<Material>("TableSurface")) { color = Palette.Hex("#3D281C") };
            reins = new LineRenderer[2];
            for (int i = 0; i < reins.Length; i++)
            {
                var line = new GameObject("Leather rein", typeof(LineRenderer)).GetComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.sharedMaterial = reinMaterial;
                line.positionCount = 7;
                line.widthMultiplier = .017f;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                reins[i] = line;
            }
            PoseReins(Seat.position + transform.right * .16f, Seat.position - transform.right * .16f);
        }

        public void SetMounted(bool value)
        {
            Mounted = value;
            parkedCollider.enabled = !value;
            if (!value) gait.Pose(0, 1, 0, true);
        }

        public void Advance(Vector3 ground, Quaternion facing, int gaitIndex, float clipSpeed, float dt, LayerMask world)
        {
            transform.SetPositionAndRotation(ground, facing);
            Vector3 forward = transform.forward;
            float front = CoastalTrail.Height(ground.x + forward.x * .88f, ground.z + forward.z * .88f);
            float back = CoastalTrail.Height(ground.x - forward.x * .88f, ground.z - forward.z * .88f);
            // Decks are level. Probe collision beneath both ends before falling back to the terrain height.
            if (Physics.Raycast(ground + forward * .88f + Vector3.up, Vector3.down, out var frontHit, 2f, world))
                front = frontHit.point.y;
            if (Physics.Raycast(ground - forward * .88f + Vector3.up, Vector3.down, out var backHit, 2f, world))
                back = backHit.point.y;
            terrainPitch = Mathf.Lerp(terrainPitch, Mathf.Clamp(-Mathf.Atan2(front - back, 1.76f) * Mathf.Rad2Deg, -18, 18),
                1 - Mathf.Exp(-10f * dt));
            modelPivot.localRotation = Quaternion.Euler(terrainPitch, 0, 0) * modelHeading;
            gait.Pose(gaitIndex, clipSpeed, dt);
        }

        public void PoseReins(Vector3 left, Vector3 right)
        {
            for (int side = 0; side < reins.Length; side++)
            {
                Vector3 start = side == 0 ? bitLeft.position : bitRight.position;
                Vector3 finish = side == 0 ? left : right;
                for (int i = 0; i < reins[side].positionCount; i++)
                {
                    float t = i / (reins[side].positionCount - 1f);
                    reins[side].SetPosition(i, Vector3.Lerp(start, finish, t) - Vector3.up * (.07f * Mathf.Sin(Mathf.PI * t)));
                }
            }
        }

        private void Update()
        {
            if (Mounted) return;
            gait?.Pose(0, 1, Time.deltaTime);
            if (Seat != null) PoseReins(Seat.position + transform.right * .16f, Seat.position - transform.right * .16f);
        }

        private void OnDestroy()
        {
            gait?.Dispose();
            if (reinMaterial != null) Destroy(reinMaterial);
        }
    }
}
