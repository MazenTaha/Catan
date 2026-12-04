using UnityEngine;

namespace Catnight
{
    /// <summary>
    /// A grazing sheep without a skeleton (the model is already head-down in the grass): it breathes, nods a
    /// little as it crops, and now and then shuffles round to a new patch, each sheep on its own rhythm.
    /// Rotation and scale only, about its feet, so it never walks through the fence.
    /// </summary>
    public sealed class Graze : MonoBehaviour
    {
        private Quaternion rest;
        private Vector3 size;
        private float phase, rate, turn, turnTarget, nextTurn;

        public void Begin(int seed)
        {
            rest = transform.localRotation;
            size = transform.localScale;
            var random = new System.Random(seed);
            phase = (float)random.NextDouble() * 20f;
            rate = .8f + (float)random.NextDouble() * .4f;
            nextTurn = Time.time + (float)random.NextDouble() * 6f;
        }

        private void Update()
        {
            float t = Time.time * rate + phase;
            float breath = Mathf.Sin(t * 1.7f) * .012f;
            float crop = Mathf.Max(0, Mathf.Sin(t * 4.3f)) * Mathf.Max(0, Mathf.Sin(t * .37f)) * 1.2f;
            if (Time.time > nextTurn)
            {
                turnTarget = Mathf.Clamp(turnTarget + (Mathf.PerlinNoise(phase, Time.time * .1f) - .5f) * 60f, -40f, 40f);
                nextTurn = Time.time + 6f + Mathf.PerlinNoise(Time.time * .2f, phase) * 7f;
            }
            turn = Mathf.MoveTowards(turn, turnTarget, 12f * Time.deltaTime);
            transform.localRotation = rest * Quaternion.Euler(crop, turn, 0);
            transform.localScale = new Vector3(size.x * (1 + breath * .5f), size.y * (1 + breath), size.z * (1 + breath * .5f));
        }
    }
}
