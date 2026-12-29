using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Branchbound
{
    public static class Cosmetics
    {
        public static readonly string[] FurNames = { "Cocoa", "Honey", "Ink", "Cloud", "Berry", "Sky", "Moss", "Tangerine", "Grape", "Rose" };
        static readonly int[] fur = { 0x7a4a2a, 0xd9a441, 0x2b2b33, 0xe9e6df, 0xb83250, 0x3d9be9, 0x5b8c3a, 0xf0762b, 0x7b4bc4, 0xf28ab2 };
        public static Color Fur(int i) { return World.Hex(fur[Mathf.Abs(i) % fur.Length]); }

        public static readonly string[] Categories = { "Hat", "Glasses", "Extra" };
        public static readonly string[][] Names =
        {
            new[] { "None", "Cap", "Top Hat", "Crown", "Party", "Leaf", "Horns" },
            new[] { "None", "Round", "Shades", "Visor" },
            new[] { "None", "Bow Tie", "Scarf", "Backpack", "Banana Charm" },
        };
        public static readonly int[][] Prices =
        {
            new[] { 0, 60, 150, 400, 100, 80, 220 },
            new[] { 0, 70, 120, 250 },
            new[] { 0, 60, 90, 180, 300 },
        };
    }

    /// <summary>Legless monkey built from primitives: head, torso, two jointed arms and hands.</summary>
    public class MonkeyAvatar : MonoBehaviour
    {
        Transform head, torso, hat, glasses, extra;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], hand = new Transform[2];
        bool local;
        int color, hatId, glassesId, extraId;
        Color? tint;

        static readonly Color Skin = World.Hex(0xf2c59a), Dark = World.Hex(0x1d1a22), White = Color.white;

        public static MonkeyAvatar Create(string name, bool isLocal)
        {
            var a = new GameObject(name).AddComponent<MonkeyAvatar>();
            a.local = isLocal;
            a.Build();
            return a;
        }

        Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 p, Vector3 s, Color c, Quaternion? r = null)
        {
            return World.Shape(type, parent, p, s, c, false, r).transform;
        }

        public void SetLook(int furColor, int hatIndex, int glassesIndex, int extraIndex)
        {
            if (furColor == color && hatIndex == hatId && glassesIndex == glassesId && extraIndex == extraId) return;
            color = furColor; hatId = hatIndex; glassesId = glassesIndex; extraId = extraIndex;
            Build();
        }

        /// <summary>Temporary fur override used to mark "it" and infected players.</summary>
        public Vector3 HeadPosition { get { return head.position; } }

        bool hidden;
        public float Size = 1f;   // looks only

        public void SetHidden(bool value)
        {
            hidden = value;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !hidden;
        }

        public void SetTint(Color? c)
        {
            if (tint == c) return;
            tint = c;
            Build();
        }

        void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                {
                var child = transform.GetChild(i);   // keep the name tag and the voice speaker
                if (child.GetComponent<TextMesh>() == null && child.GetComponent<AudioSource>() == null)
                    DestroyImmediate(child.gameObject);
            }
            Color f = tint ?? Cosmetics.Fur(color);
            const PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;

            head = Group("Head", transform);
            Part(S, head, Vector3.zero, new Vector3(0.34f, 0.32f, 0.3f), f);
            Part(S, head, new Vector3(0, -0.02f, 0.1f), new Vector3(0.26f, 0.22f, 0.12f), Skin);
            Part(S, head, new Vector3(0, -0.07f, 0.15f), new Vector3(0.18f, 0.12f, 0.1f), Skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(S, head, new Vector3(s * 0.18f, 0.03f, 0), new Vector3(0.13f, 0.13f, 0.05f), f);
                Part(S, head, new Vector3(s * 0.19f, 0.03f, 0.02f), new Vector3(0.07f, 0.07f, 0.03f), Skin);
                Part(S, head, new Vector3(s * 0.065f, 0.035f, 0.16f), Vector3.one * 0.055f, White);
                Part(S, head, new Vector3(s * 0.065f, 0.035f, 0.187f), Vector3.one * 0.028f, Dark);
            }
            hat = Group("Hat", head);
            switch (hatId)
            {
                case 1:
                    Part(S, hat, new Vector3(0, 0.12f, 0), new Vector3(0.28f, 0.16f, 0.28f), World.Hex(0xd63a3a));
                    Part(C, hat, new Vector3(0, 0.12f, 0.17f), new Vector3(0.18f, 0.02f, 0.12f), World.Hex(0xd63a3a));
                    break;
                case 2:
                    Part(Y, hat, new Vector3(0, 0.15f, 0), new Vector3(0.34f, 0.01f, 0.34f), Dark);
                    Part(Y, hat, new Vector3(0, 0.26f, 0), new Vector3(0.22f, 0.11f, 0.22f), Dark);
                    break;
                case 3:
                    Part(Y, hat, new Vector3(0, 0.17f, 0), new Vector3(0.22f, 0.035f, 0.22f), World.Hex(0xffcc22));
                    for (int i = 0; i < 5; i++)
                        Part(C, hat, Quaternion.Euler(0, i * 72, 0) * new Vector3(0, 0.23f, 0.09f), Vector3.one * 0.05f,
                            World.Hex(0xffcc22), Quaternion.Euler(0, i * 72, 45));
                    break;
                case 4:
                    for (int i = 0; i < 5; i++)
                        Part(Y, hat, new Vector3(0, 0.16f + i * 0.045f, 0), new Vector3(0.18f - i * 0.035f, 0.023f, 0.18f - i * 0.035f),
                            i % 2 == 0 ? World.Hex(0xff5fa2) : World.Hex(0x35d0c0));
                    break;
                case 5:
                    Part(S, hat, new Vector3(0.04f, 0.18f, 0), new Vector3(0.26f, 0.03f, 0.14f), World.Hex(0x4fbf3f), Quaternion.Euler(0, 25, 15));
                    Part(Y, hat, new Vector3(-0.05f, 0.17f, 0), new Vector3(0.02f, 0.04f, 0.02f), World.Hex(0x2f7a28));
                    break;
                case 6:
                    for (int s = -1; s <= 1; s += 2)
                        Part(S, hat, new Vector3(s * 0.1f, 0.18f, 0.02f), new Vector3(0.05f, 0.15f, 0.05f), World.Hex(0xfff0c8), Quaternion.Euler(0, 0, -s * 30));
                    break;
            }
            glasses = Group("Glasses", head);
            if (glassesId == 1 || glassesId == 2)
            {
                var lens = glassesId == 1 ? World.Hex(0x9fdcff) : Dark;
                for (int s = -1; s <= 1; s += 2)
                    Part(glassesId == 1 ? S : C, glasses, new Vector3(s * 0.068f, 0.035f, 0.198f), new Vector3(0.085f, 0.065f, 0.012f), lens);
                Part(C, glasses, new Vector3(0, 0.045f, 0.2f), new Vector3(0.06f, 0.012f, 0.008f), Dark);
            }
            else if (glassesId == 3)
                Part(C, glasses, new Vector3(0, 0.04f, 0.19f), new Vector3(0.26f, 0.06f, 0.04f), World.Hex(0x36f2ff));

            torso = Group("Torso", transform);
            Part(S, torso, Vector3.zero, new Vector3(0.38f, 0.44f, 0.28f), f);
            Part(S, torso, new Vector3(0, -0.02f, 0.08f), new Vector3(0.25f, 0.3f, 0.14f), Skin);
            extra = Group("Extra", torso);
            if (extraId == 1)
            {
                for (int s = -1; s <= 1; s += 2)
                    Part(C, extra, new Vector3(s * 0.045f, 0.14f, 0.15f), new Vector3(0.07f, 0.05f, 0.03f), World.Hex(0xd63a3a), Quaternion.Euler(0, 0, s * 20));
            }
            else if (extraId == 2)
            {
                Part(Y, extra, new Vector3(0, 0.18f, 0), new Vector3(0.3f, 0.035f, 0.26f), World.Hex(0x2fae6b));
                Part(C, extra, new Vector3(0.08f, 0.04f, 0.15f), new Vector3(0.07f, 0.22f, 0.03f), World.Hex(0x2fae6b));
            }
            else if (extraId == 3)
                Part(C, extra, new Vector3(0, 0.02f, -0.19f), new Vector3(0.24f, 0.28f, 0.13f), World.Hex(0x3567d6));
            else if (extraId == 4)
                Part(S, extra, new Vector3(0, 0.06f, 0.17f), new Vector3(0.05f, 0.13f, 0.04f), World.Hex(0xffdd33), Quaternion.Euler(0, 0, 30));

            for (int i = 0; i < 2; i++)
            {
                upper[i] = Part(Y, transform, Vector3.zero, Vector3.one * 0.1f, f);
                lower[i] = Part(Y, transform, Vector3.zero, Vector3.one * 0.09f, f);
                hand[i] = Group("Hand", transform);
                float side = i == 0 ? -1 : 1;
                Part(S, hand[i], Vector3.zero, new Vector3(0.13f, 0.09f, 0.15f), Skin);
                Part(S, hand[i], new Vector3(-side * 0.065f, 0, 0.02f), new Vector3(0.05f, 0.05f, 0.09f), Skin);
                for (int k = -1; k <= 1; k++)
                    Part(S, hand[i], new Vector3(k * 0.035f, 0, 0.08f), new Vector3(0.035f, 0.04f, 0.07f), f);
            }

            if (hidden) SetHidden(true);

            // Your own head would block the camera, but should still appear in your shadow.
            if (local)
                foreach (var r in head.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        static void Segment(Transform t, Vector3 a, Vector3 b, float width)
        {
            Vector3 d = b - a;
            t.position = (a + b) * 0.5f;
            if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            t.localScale = new Vector3(width, Mathf.Max(0.01f, d.magnitude * 0.5f), width);
        }

        public void SetPose(Vector3 headPos, Quaternion headRot, Vector3 leftPos, Quaternion leftRot, Vector3 rightPos, Quaternion rightRot)
        {
            head.SetPositionAndRotation(headPos, headRot);
            head.localScale = torso.localScale = hand[0].localScale = hand[1].localScale = Vector3.one * Size;
            Quaternion yaw = Quaternion.Euler(0, headRot.eulerAngles.y, 0);
            torso.SetPositionAndRotation(headPos + Vector3.down * 0.35f - yaw * Vector3.forward * 0.05f, yaw);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                Vector3 target = i == 0 ? leftPos : rightPos;
                hand[i].SetPositionAndRotation(target, i == 0 ? leftRot : rightRot);
                Vector3 shoulder = torso.position + yaw * new Vector3(side * 0.19f, 0.1f, 0);
                // Two-bone IK with a bend towards the outside and down.
                Vector3 to = target - shoulder;
                float bone = Mathf.Max(0.38f, to.magnitude * 0.5f);   // stretches for long arms
                float half = Mathf.Min(to.magnitude * 0.5f, bone);
                float bend = Mathf.Sqrt(Mathf.Max(0, bone * bone - half * half));
                Vector3 pole = Vector3.ProjectOnPlane(yaw * new Vector3(side, -0.6f, -0.4f), to).normalized;
                Vector3 elbow = shoulder + to * 0.5f + pole * bend;
                Segment(upper[i], shoulder, elbow, 0.1f * Size);
                Segment(lower[i], elbow, target, 0.085f * Size);
            }
        }
    }
}
