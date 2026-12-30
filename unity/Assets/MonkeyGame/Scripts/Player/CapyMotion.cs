using UnityEngine;

namespace Branchbound
{
    /// <summary>The capybara plush: little hops, head tilts, ear wiggles, peeking eyes and hearts.</summary>
    public class CapyMotion : MonoBehaviour
    {
        public string move;
        public float side;
        Vector3 start;

        void Start() { start = transform.localPosition; Update(); }

        void Update()
        {
            float t = Time.time;
            if (move == "capy")
            {
                // Floats gently, and every 4 seconds does two happy hops with a squash on landing.
                float beat = t % 4f;
                float hop = beat < 0.8f ? Mathf.Abs(Mathf.Sin(beat / 0.4f * Mathf.PI)) : 0f;
                float breathe = 0.025f * Mathf.Sin(t * 2.6f);
                float squash = beat < 0.9f ? 0.1f * (hop - 0.5f) : breathe;
                transform.localPosition = start + Vector3.up * (0.05f * hop + 0.012f * Mathf.Sin(t * 1.7f));
                transform.localScale = new Vector3(1f - squash * 0.6f, 1f + squash, 1f - squash * 0.6f);
            }
            else if (move == "capyhead")
                transform.localRotation = Quaternion.Euler(4f * Mathf.Sin(t * 0.9f), 14f * Mathf.Sin(t * 0.6f), 11f * Mathf.Sin(t * 1.3f));
            else if (move == "ear")
            {
                float twitch = (t + (side > 0 ? 0f : 0.15f)) % 3f;
                float flick = twitch < 0.5f ? Mathf.Sin(twitch * Mathf.PI * 8f) * 22f : 0f;
                transform.localRotation = Quaternion.Euler(0, 0, -side * (8f + flick));
            }
            else if (move == "shut" || move == "peek")
            {
                bool open = t % 5f > 3.2f && t % 5f < 4.6f;
                transform.localScale = open == (move == "peek") ? Vector3.one : Vector3.zero;
            }
            else if (move == "heart")
            {
                float rise = (t / 3f + side * 0.5f) % 1f;   // side gives each heart its own timing
                transform.localPosition = start + new Vector3(Mathf.Sin(rise * 7f) * 0.015f, rise * 0.14f, 0);
                transform.localScale = Vector3.one * Mathf.Sin(rise * Mathf.PI);
            }
        }
    }
}
