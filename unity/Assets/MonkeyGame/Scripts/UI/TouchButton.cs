using System;
using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>A physical button: slap it with a hand in VR, tap it on a phone.</summary>
    public class TouchButton : MonoBehaviour
    {
        static readonly List<TouchButton> all = new List<TouchButton>();
        static float lockedUntil;

        Action action;
        Collider box;
        readonly bool[] inside = new bool[2];

        public static TouchButton Create(Transform parent, Vector3 position, Vector2 size, string label, Color color, Action action)
        {
            var go = World.Box(parent, position, new Vector3(size.x, size.y, 0.06f), color, true, 0, 0.25f);
            go.name = "Button " + label;
            var b = go.AddComponent<TouchButton>();
            b.box = go.GetComponent<Collider>();
            b.box.isTrigger = true;     // locomotion ignores triggers
            b.action = action;
            float height = Mathf.Min(size.y * 0.5f, size.x * 1.7f / Mathf.Max(1, label.Length));
            var text = World.Label(parent, position + new Vector3(0, 0, -0.04f), label, height, Color.white);
            text.name = "Text " + label;
            return b;
        }

        /// <summary>Stops a freshly built page from being pressed by the hand that opened it.</summary>
        public static void Lock() { lockedUntil = Time.unscaledTime + 0.35f; }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        void Press()
        {
            if (Time.unscaledTime < lockedUntil) return;
            Lock();
            if (action != null) action();
        }

        public static void CheckHands(PlayerRig rig)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count) continue;
                var b = all[i];
                for (int h = 0; h < 2; h++)
                {
                    Vector3 p = rig.HandPosition(h);
                    bool now = (b.box.ClosestPoint(p) - p).sqrMagnitude < 0.09f * 0.09f;
                    bool entered = now && !b.inside[h];
                    b.inside[h] = now;
                    if (entered) { rig.Source.Haptic(h, 0.5f); b.Press(); }
                }
            }
        }

        public static bool Tap(Camera camera, Vector2 screen)
        {
            var ray = camera.ScreenPointToRay(screen);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return false;
            var b = hit.collider.GetComponent<TouchButton>();
            if (b == null) return false;
            b.Press();
            return true;
        }
    }
}
