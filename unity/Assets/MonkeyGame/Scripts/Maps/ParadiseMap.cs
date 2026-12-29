using UnityEngine;

namespace Branchbound
{
    /// <summary>Banana Paradise's Meet the Owner garden: warm wood, gold, red accents and palms.</summary>
    public static class ParadiseMap
    {
        public static readonly Vector3 Throne = new Vector3(0, 1.5f, 5.2f);
        public static readonly Vector3 MeetingSpot = new Vector3(0, 1.2f, -2.2f);

        static readonly Color Wood = World.Hex(0xe0a94a), DarkWood = World.Hex(0x8a5a2b), Gold = World.Hex(0xffc81f),
            Red = World.Hex(0xc0392f), Leaf = World.Hex(0x2f9a4a), Cream = World.Hex(0xfff0c2), Ink = World.Hex(0x4a2e14);

        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            info.spawn = new Vector3(0, 1.2f, -8);
            info.sky = World.Hex(0xffdf9e);
            info.ambient = World.Hex(0xb89c74);
            info.sun = World.Hex(0xffe2ad);
            info.fogDensity = 0.006f;

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(26, 1, 26), Wood);
            for (int x = -12; x <= 12; x += 2) World.Box(root, new Vector3(x, 0.005f, 0), new Vector3(0.05f, 0.01f, 26), DarkWood, false);
            Maps.Walls(root, 13, 6, DarkWood);
            for (int i = -10; i <= 10; i += 5)     // red banners with gold trim on the side walls
                for (int s = -1; s <= 1; s += 2)
                {
                    World.Box(root, new Vector3(s * 12.2f, 3.6f, i), new Vector3(0.1f, 2.4f, 1.1f), Red, false);
                    World.Box(root, new Vector3(s * 12.15f, 4.85f, i), new Vector3(0.12f, 0.15f, 1.3f), Gold, false, 0, 0.3f);
                }

            // Stage with front steps and a ramp on the left.
            World.Box(root, new Vector3(0, 0.4f, 3.5f), new Vector3(8, 0.8f, 6), DarkWood);
            World.Box(root, new Vector3(0, 0.82f, 3.5f), new Vector3(7.6f, 0.06f, 5.6f), Wood);
            World.Box(root, new Vector3(0, 0.86f, 3.6f), new Vector3(1.6f, 0.04f, 5), Red);
            World.Box(root, new Vector3(0, 0.74f, 0.48f), new Vector3(8.1f, 0.14f, 0.08f), Gold, false, 0, 0.3f);
            for (int i = 0; i < 2; i++)
                World.Box(root, new Vector3(0, 0.13f + i * 0.13f, -0.2f + i * 0.35f), new Vector3(2.4f, 0.26f + i * 0.26f, 0.35f), Wood);
            World.Shape(PrimitiveType.Cube, root, new Vector3(-5.3f, 0.35f, 3.5f), new Vector3(2.9f, 0.15f, 2.2f), Wood, true,
                Quaternion.Euler(0, 0, 17));

            // Owner throne.
            var t = new Vector3(0, 0.85f, 5.3f);
            World.Box(root, t + new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.5f, 1), DarkWood);
            World.Box(root, t + new Vector3(0, 0.55f, -0.05f), new Vector3(1.1f, 0.12f, 0.85f), Red);
            World.Box(root, t + new Vector3(0, 1.35f, 0.42f), new Vector3(1.3f, 1.7f, 0.18f), Gold, true, 0, 0.25f);
            World.Box(root, t + new Vector3(0, 1.3f, 0.31f), new Vector3(0.85f, 1.2f, 0.05f), Red, false);
            for (int s = -1; s <= 1; s += 2)
            {
                World.Box(root, t + new Vector3(s * 0.65f, 0.72f, 0), new Vector3(0.18f, 0.2f, 1), Gold, true, 0, 0.25f);
                World.Ball(root, t + new Vector3(s * 0.65f, 2.3f, 0.42f), Vector3.one * 0.25f, Gold, false, 0.5f);
                Banana(root, t + new Vector3(s * 0.3f, 2.35f, 0.42f), 0.45f, s * 30);
            }
            World.Label(root, t + new Vector3(0, 1.95f, 0.3f), "OWNER ONLY", 0.14f, Cream);

            // The big sign.
            World.Box(root, new Vector3(0, 4.3f, 7.4f), new Vector3(8.4f, 1.7f, 0.2f), Ink);
            World.Box(root, new Vector3(0, 5.2f, 7.4f), new Vector3(8.6f, 0.14f, 0.26f), Gold, false, 0, 0.4f);
            World.Box(root, new Vector3(0, 3.4f, 7.4f), new Vector3(8.6f, 0.14f, 0.26f), Gold, false, 0, 0.4f);
            World.Label(root, new Vector3(0, 4.3f, 7.25f), "MEET THE OWNER", 0.85f, Gold);
            for (int s = -1; s <= 1; s += 2)
            {
                World.Beam(root, new Vector3(s * 4.2f, 0, 7.5f), new Vector3(s * 4.2f, 5.4f, 7.5f), 0.15f, DarkWood);
                for (int k = 0; k < 3; k++) Banana(root, new Vector3(s * (4.4f + k * 0.12f), 4.9f - k * 0.3f, 7.2f), 0.8f, s * (40 + k * 20));
            }

            // Photo corner on the right wall (look towards +X).
            World.Box(root, new Vector3(9, 0.04f, -2), new Vector3(4, 0.08f, 6), Red);
            World.Box(root, new Vector3(11.9f, 2.4f, -2), new Vector3(0.15f, 3.6f, 6), World.Hex(0x1f7a5c));
            Turned(root, new Vector3(11.8f, 3.5f, -2), "BANANA PARADISE", 0.55f, Gold);
            Turned(root, new Vector3(11.8f, 2.8f, -2), "I met the owner!", 0.25f, Cream);
            for (int s = -1; s <= 1; s += 2)
            {
                Palm(root, new Vector3(11, 0, -2 + s * 3.6f), 3.6f);
                for (int k = 0; k < 4; k++) Banana(root, new Vector3(11.7f, 1.3f + k * 0.8f, -2 + s * 2.7f), 0.7f, s * 35);
                Lantern(root, new Vector3(9.6f, 4.3f, -2 + s * 2.4f));
            }

            // Golden banana statue on a decorated pedestal.
            var g = new Vector3(-8.5f, 0, 5);
            World.Beam(root, g, g + Vector3.up * 0.5f, 1.4f, DarkWood);
            World.Beam(root, g + Vector3.up * 0.5f, g + Vector3.up * 1.2f, 1f, Red);
            World.Beam(root, g + Vector3.up * 1.2f, g + Vector3.up * 1.4f, 1.15f, Gold);
            Banana(root, g + Vector3.up * 3f, 4.2f, 65);
            World.Label(root, g + new Vector3(0, 0.85f, -1.05f), "THE GOLDEN BANANA", 0.16f, Cream);

            // Information board.
            var b = new Vector3(-5.5f, 1.5f, -5.5f);
            World.Box(root, b, new Vector3(3, 1.6f, 0.12f), Ink);
            World.Beam(root, b + new Vector3(-1.3f, -1.5f, 0), b + new Vector3(-1.3f, -0.7f, 0), 0.08f, DarkWood);
            World.Beam(root, b + new Vector3(1.3f, -1.5f, 0), b + new Vector3(1.3f, -0.7f, 0), 0.08f, DarkWood);
            World.Label(root, b + new Vector3(0, 0, -0.08f),
                "WELCOME, FRIEND!\nMeet Defied_Banana, the creator.\nTake pictures together.\nAsk your questions.\nRelax and enjoy the jungle.", 0.16f, Cream);

            // Meeting spot and queue path.
            World.Beam(root, new Vector3(0, 0, -2.2f), new Vector3(0, 0.03f, -2.2f), 0.6f, Gold, false);
            for (int i = 1; i <= 5; i++) World.Beam(root, new Vector3(i * 0.9f, 0, -3.4f), new Vector3(i * 0.9f, 0.02f, -3.4f), 0.25f, Cream, false);

            foreach (var p in new[] { new Vector3(-11, 0, -11), new Vector3(11, 0, -11), new Vector3(-11, 0, -2), new Vector3(-11, 0, 11),
                new Vector3(11, 0, 11), new Vector3(-6, 0, 10), new Vector3(6, 0, 10) }) Palm(root, p, Maps.Range(r, 3.5f, 5f));
            for (int i = 0; i < 40; i++)     // ferns along the edges
            {
                float side = i % 2 == 0 ? -11.5f : 11.5f;
                var p = i < 20 ? new Vector3(side, 0.3f, Maps.Range(r, 2, 11)) : new Vector3(Maps.Range(r, -11, 11), 0.3f, 11.5f);
                World.Ball(root, p, new Vector3(1, 0.6f, 1), i % 3 == 0 ? World.Hex(0x58b947) : Leaf, false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Lantern(root, new Vector3(s * 3.5f, 3.2f, 1));
                Lantern(root, new Vector3(s * 7f, 3.6f, -7));
                var lamp = new GameObject("Warm light").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(s * 4, 4, 2);
                lamp.type = LightType.Point;
                lamp.color = World.Hex(0xffc46b);
                lamp.range = 10f;
                lamp.intensity = 0.8f;
            }
        }

        static void Turned(Transform root, Vector3 p, string text, float height, Color color)
        {
            World.Label(root, p, text, height, color).transform.localRotation = Quaternion.Euler(0, 90, 0);
        }

        static void Banana(Transform root, Vector3 centre, float length, float tilt)
        {
            var turn = Quaternion.Euler(0, 0, tilt);
            for (int i = -4; i <= 4; i++)
            {
                float x = i / 8f * length, curve = (i / 4f) * (i / 4f) * length * 0.18f, thick = length * (0.22f - Mathf.Abs(i) * 0.025f);
                World.Ball(root, centre + turn * new Vector3(x, curve, 0), Vector3.one * thick, Gold, false, 0.35f);
            }
            World.Ball(root, centre + turn * new Vector3(length * 0.54f, length * 0.2f, 0), Vector3.one * length * 0.08f, DarkWood, false);
        }

        static void Palm(Transform root, Vector3 foot, float height)
        {
            World.Beam(root, foot, foot + Vector3.up * height, 0.2f, DarkWood);
            for (int i = 0; i < 6; i++)
            {
                var turn = Quaternion.Euler(0, i * 60, 0);
                World.Shape(PrimitiveType.Sphere, root, foot + Vector3.up * height + turn * new Vector3(0, -0.1f, 0.8f),
                    new Vector3(0.5f, 0.1f, 1.8f), Leaf, false, turn * Quaternion.Euler(20, 0, 0));
            }
            World.Ball(root, foot + Vector3.up * (height - 0.25f), Vector3.one * 0.35f, Gold, false, 0.2f);
        }

        static void Lantern(Transform root, Vector3 p)
        {
            World.Ball(root, p, new Vector3(0.35f, 0.45f, 0.35f), World.Hex(0xffb347), false, 1f);
            World.Box(root, p + Vector3.up * 0.27f, new Vector3(0.22f, 0.07f, 0.22f), Red, false);
        }
    }
}
