using UnityEngine;

namespace Branchbound
{
    /// <summary>A gentle floating motion for pets and the halo.</summary>
    public class Bob : MonoBehaviour
    {
        Vector3 start;

        void Start() { start = transform.localPosition; }

        void Update() { transform.localPosition = start + Vector3.up * (0.025f * Mathf.Sin(Time.time * 2f)); }
    }
}
