using UnityEngine;

namespace Branchbound
{
    /// <summary>A slow wing beat.</summary>
    public class Flap : MonoBehaviour
    {
        public float side = 1;

        void Update() { transform.localRotation = Quaternion.Euler(0, side * (14f + 12f * Mathf.Sin(Time.time * 2.4f)), 0); }
    }
}
