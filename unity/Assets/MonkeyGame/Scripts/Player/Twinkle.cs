using UnityEngine;

namespace Branchbound
{
    /// <summary>Makes a sparkle grow and shrink.</summary>
    public class Twinkle : MonoBehaviour
    {
        public float phase;

        void Update()
        {
            float glint = Mathf.Abs(Mathf.Sin(Time.time * 2.2f + phase));
            transform.localScale = Vector3.one * (0.15f + 0.85f * glint * glint);
        }
    }
}
