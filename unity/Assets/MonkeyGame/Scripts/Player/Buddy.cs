using UnityEngine;

namespace Branchbound
{
    /// <summary>A tiny monkey that sits on a shoulder, looks around, blinks and swings its tail.</summary>
    public class Buddy : MonoBehaviour
    {
        Transform head, tail;
        readonly Transform[] eyes = new Transform[2];
        Quaternion look = Quaternion.identity;
        float nextLook, blinkAt;

        static Transform Part(Transform parent, Vector3 at, Vector3 size, Color color, Quaternion? turn = null)
        {
            return World.Shape(PrimitiveType.Sphere, parent, at, size, color, false, turn).transform;
        }

        static Transform Group(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        public static void Create(Transform parent, Vector3 seat, Color fur, Color skin)
        {
            var root = Group("Buddy", parent, seat);
            var buddy = root.gameObject.AddComponent<Buddy>();
            Color dark = World.Hex(0x1d1a22);

            Part(root, new Vector3(0, 0.045f, 0), new Vector3(0.078f, 0.092f, 0.066f), fur);        // body
            Part(root, new Vector3(0, 0.04f, 0.025f), new Vector3(0.048f, 0.06f, 0.028f), skin);    // tummy
            for (int s = -1; s <= 1; s += 2)
            {
                Part(root, new Vector3(s * 0.04f, 0.045f, 0.012f), new Vector3(0.024f, 0.062f, 0.024f), fur,
                    Quaternion.Euler(-20, 0, s * 18));                                              // arm
                Part(root, new Vector3(s * 0.033f, 0.012f, 0.036f), new Vector3(0.028f, 0.022f, 0.048f), skin);   // foot
            }

            buddy.head = Group("Head", root, new Vector3(0, 0.115f, 0));
            var h = buddy.head;
            Part(h, Vector3.zero, new Vector3(0.098f, 0.092f, 0.086f), fur);
            Part(h, new Vector3(0, -0.006f, 0.028f), new Vector3(0.074f, 0.064f, 0.038f), skin);
            Part(h, new Vector3(0, -0.02f, 0.043f), new Vector3(0.048f, 0.032f, 0.028f), skin);
            Part(h, new Vector3(0, -0.028f, 0.057f), new Vector3(0.022f, 0.004f, 0.004f), dark);     // mouth
            Part(h, new Vector3(0, 0.05f, 0.004f), new Vector3(0.014f, 0.032f, 0.014f), fur, Quaternion.Euler(20, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                Part(h, new Vector3(s * 0.053f, 0.008f, 0), new Vector3(0.04f, 0.04f, 0.018f), fur);
                Part(h, new Vector3(s * 0.056f, 0.008f, 0.007f), new Vector3(0.022f, 0.022f, 0.01f), skin);
                var eye = Group("Eye", h, new Vector3(s * 0.019f, 0.01f, 0.046f));
                buddy.eyes[(s + 1) / 2] = eye;
                Part(eye, Vector3.zero, Vector3.one * 0.022f, Color.white);
                Part(eye, new Vector3(0, 0, 0.01f), Vector3.one * 0.012f, dark);
            }

            buddy.tail = Group("Tail", root, new Vector3(0, 0.02f, -0.03f));
            for (int i = 0; i < 10; i++)   // hangs down behind, curling at the end
            {
                float a = i * 0.36f;
                Part(buddy.tail, new Vector3(0, -Mathf.Sin(a) * 0.045f - i * 0.004f, -(1f - Mathf.Cos(a)) * 0.035f - i * 0.002f),
                    Vector3.one * (0.022f - i * 0.0011f), fur);
            }
        }

        void Update()
        {
            float now = Time.time;
            if (now >= nextLook)   // choose somewhere new to look, sometimes with a curious head tilt
            {
                look = Quaternion.Euler(Random.Range(-22f, 18f), Random.Range(-75f, 75f), Random.Range(-14f, 14f));
                nextLook = now + Random.Range(0.8f, 2.4f);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, look, 1f - Mathf.Exp(-7f * Time.deltaTime));
            if (now > blinkAt + 0.12f) blinkAt = now + Random.Range(1.5f, 4f);
            float open = now > blinkAt ? 0.1f : 1f;
            eyes[0].localScale = eyes[1].localScale = new Vector3(1f, open, 1f);
            tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * 1.8f) * 14f);
        }
    }
}
