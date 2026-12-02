using UnityEngine;

namespace Catnight
{
    internal sealed class CoastSheep : MonoBehaviour
    {
        private readonly Transform[] legs = new Transform[4];
        private readonly Quaternion[] legRest = new Quaternion[4];
        private Transform head, tail;
        private Quaternion headRest, tailRest;
        private Vector2 meadow, forage;
        private float timer, stride, phase;
        private bool walking;

        public void Initialize(GameObject model, Vector2 home, float phaseOffset)
        {
            meadow = home;
            phase = phaseOffset;
            forage = home;
            transform.position = CoastalTrail.Ground(home);
            var pivot = model.transform.parent;
            head = CoastHorse.Bone(model, "Head");
            tail = CoastHorse.Bone(model, "Tail");
            Vector3 front = pivot.InverseTransformDirection(head.position - pivot.position);
            pivot.localRotation = Quaternion.Euler(0, -Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg, 0);
            headRest = head.localRotation;
            tailRest = tail.localRotation;
            string[] names = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i] = CoastHorse.Bone(model, names[i]);
                legRest[i] = legs[i].localRotation;
            }
            timer = 1.5f + phase * .68f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            timer -= dt;
            if (timer <= 0)
            {
                walking = !walking;
                float angle = phase + Time.time * .23f;
                forage = meadow + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 1.12f;
                timer = walking ? 2.8f : 3.6f + phase * .32f;
            }
            Vector3 target = CoastalTrail.Ground(forage);
            Vector3 at = transform.position;
            Vector3 direction = target - at;
            direction.y = 0;
            bool moving = walking && direction.sqrMagnitude > .012f;
            if (moving)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 160 * dt);
                Vector3 next = Vector3.MoveTowards(at, target, .48f * dt);
                transform.position = CoastalTrail.Ground(new Vector2(next.x, next.z));
            }
            stride = Mathf.MoveTowards(stride, moving ? 1 : 0, dt * 4);
            float tick = Time.time * 7 + phase;
            Vector3 axis = transform.right;
            for (int i = 0; i < legs.Length; i++)
                limbs(legs[i], legRest[i], axis, Mathf.Sin(tick + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 18 * stride, dt);
            float bite = moving ? Mathf.Sin(tick) * 4 : 17 + Mathf.Sin(tick * .47f) * 9;
            limbs(head, headRest, axis, bite, dt);
            limbs(tail, tailRest, transform.forward, Mathf.Sin(tick * .85f) * 12, dt);
        }

        private static void limbs(Transform joint, Quaternion rest, Vector3 axis, float angle, float dt)
        {
            Quaternion target = Quaternion.AngleAxis(angle, joint.parent.InverseTransformDirection(axis)) * rest;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, target, 1 - Mathf.Exp(-11 * dt));
        }
    }
}
