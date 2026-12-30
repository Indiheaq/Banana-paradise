using UnityEngine;

namespace Branchbound
{
    /// <summary>Makes a flame jump up and down.</summary>
    public class Flicker : MonoBehaviour
    {
        void Update()
        {
            float phase = transform.localPosition.x * 37f + transform.localPosition.z * 53f;
            transform.localScale = new Vector3(1f, 0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, phase), 1f);
        }
    }
}
