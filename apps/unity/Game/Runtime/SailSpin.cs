using UnityEngine;

namespace Catnight
{
    /// <summary>Turns a windmill's sails about their axle (the pivot's forward axis) at a steady rate.</summary>
    public sealed class SailSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 16f;

        private void Update() => transform.Rotate(0, 0, DegreesPerSecond * Time.deltaTime, Space.Self);
    }
}
