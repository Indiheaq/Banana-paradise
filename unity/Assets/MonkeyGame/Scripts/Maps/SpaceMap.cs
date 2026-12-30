using UnityEngine;

namespace Branchbound
{
    /// <summary>
    /// Zero gravity station. Gravity is very low rather than none, so nobody gets stranded in mid air.
    /// Push off anything and float.
    /// </summary>
    public static class SpaceMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color hull = World.Hex(0xc3cbe0), dark = World.Hex(0x3d4266), teal = World.Hex(0x39f0d0), pink = World.Hex(0xff5fd2),
                gold = World.Hex(0xffc933), rock = World.Hex(0x7d6a86);
            info.gravity = 0.35f;
            info.killY = -16f;
            info.fogDensity = 0f;
            info.sky = World.Hex(0x080720);
            info.ambient = World.Hex(0x747aa6);
            info.spawn = new Vector3(0, 1.2f, 0);

            // Invisible walls and roof keep floaters inside; glowing edges show where they are.
            const float Half = 26, Top = 24, Bottom = -14;
            for (int s = -1; s <= 1; s += 2)
            {
                Hide(World.Box(root, new Vector3(s * Half, (Top + Bottom) / 2, 0), new Vector3(1, Top - Bottom, Half * 2), dark));
                Hide(World.Box(root, new Vector3(0, (Top + Bottom) / 2, s * Half), new Vector3(Half * 2, Top - Bottom, 1), dark));
                for (int t = -1; t <= 1; t += 2)
                {
                    World.Box(root, new Vector3(s * 25.3f, 5, t * 25.3f), new Vector3(0.15f, Top - Bottom - 2, 0.15f), teal, false, 0, 1f);
                    World.Box(root, new Vector3(0, t > 0 ? Top - 1 : Bottom + 2, s * 25.3f), new Vector3(50, 0.15f, 0.15f), pink, false, 0, 1f);
                    World.Box(root, new Vector3(s * 25.3f, t > 0 ? Top - 1 : Bottom + 2, 0), new Vector3(0.15f, 0.15f, 50), pink, false, 0, 1f);
                }
            }
            Hide(World.Box(root, new Vector3(0, Top, 0), new Vector3(Half * 2, 1, Half * 2), dark));

            // Launch deck.
            World.Beam(root, new Vector3(0, -0.6f, 0), Vector3.zero, 5.5f, hull);
            Ring(root, new Vector3(0, 0.02f, 0), Quaternion.identity, 5.6f, 24, 0.12f, teal);

            // Big rings to fly through and pull yourself around.
            Ring(root, new Vector3(0, 6, 11), Quaternion.Euler(90, 0, 0), 3.4f, 18, 0.25f, gold);
            Ring(root, new Vector3(-12, 9, 6), Quaternion.Euler(90, 50, 0), 3, 16, 0.22f, pink);
            Ring(root, new Vector3(12, 5, -8), Quaternion.Euler(90, -40, 0), 3, 16, 0.22f, teal);
            Ring(root, new Vector3(-6, 14, -12), Quaternion.Euler(35, 0, 20), 3.6f, 18, 0.22f, gold);

            // Station core with docking arms.
            var core = new Vector3(0, 12, 0);
            World.Ball(root, core, Vector3.one * 5, hull);
            Ring(root, core, Quaternion.Euler(12, 0, 8), 5, 28, 0.3f, dark);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward;
                World.Beam(root, core + d * 2.4f, core + d * 9, 0.28f, hull);
                World.Box(root, core + d * 10.2f, new Vector3(2.6f, 2.6f, 2.6f), dark, true, i * 90 + 45);
                World.Ball(root, core + d * 10.2f + Vector3.up * 1.7f, Vector3.one * 0.5f, i % 2 == 0 ? teal : pink, false, 1f);
                for (int s = -1; s <= 1; s += 2)   // solar panels
                    World.Box(root, core + d * 6.5f + Vector3.up * s * 1.7f, new Vector3(2.4f, 0.12f, 1.4f), World.Hex(0x2456c9), true, i * 90 + 45, 0.25f);
            }

            // Floating handholds everywhere.
            for (int i = 0; i < 60; i++)
            {
                var p = new Vector3(Maps.Range(r, -23, 23), Maps.Range(r, -9, 20), Maps.Range(r, -23, 23));
                if (new Vector2(p.x, p.z).magnitude < 6 && p.y < 6) continue;   // space around the deck
                if ((p - core).magnitude < 7 || (p.x > 6 && p.z > 6)) continue;   // core and course
                int kind = i % 4;
                if (kind == 0) World.Ball(root, p, Vector3.one * Maps.Range(r, 1.4f, 3), rock);
                else if (kind == 1) World.Box(root, p, Vector3.one * Maps.Range(r, 0.9f, 1.8f), i % 8 == 1 ? hull : dark, true, Maps.Range(r, 0, 90));
                else
                {
                    Vector3 d = Random(r) * Maps.Range(r, 1.2f, 2.4f);
                    World.Beam(root, p - d, p + d, 0.14f, kind == 2 ? teal : pink);
                }
            }

            foreach (var p in new[] { new Vector3(-3.6f, 0.1f, 2), new Vector3(3.6f, 0.1f, -2), new Vector3(-20, -6, -20), new Vector3(20, -6, -20) })
                World.Box(root, p, new Vector3(1.6f, 0.2f, 1.6f), teal, true, 0, 0.8f).AddComponent<Surface>().bounce = 5f;

            for (int i = 0; i < 260; i++) World.Box(root, Random(r) * 100, Vector3.one * Maps.Range(r, 0.2f, 0.6f), Color.white, false, 0, 1f);
            World.Ball(root, new Vector3(-55, 22, 60), Vector3.one * 34, World.Hex(0xd9774e), false, 0.3f);
            Ring(root, new Vector3(-55, 22, 60), Quaternion.Euler(22, 0, 18), 27, 60, 1.1f, World.Hex(0xe8c38a), false);
            World.Ball(root, new Vector3(60, 40, -30), Vector3.one * 11, World.Hex(0x9fb4ff), false, 0.4f);

            Maps.Course(root, info, teal, dark, 100,   // baseY above every step: platforms float
                new Vector3(8, 1, 8), new Vector3(10, 2.5f, 11), new Vector3(10, 4, 15), new Vector3(14, 6, 17),
                new Vector3(18, 7.5f, 14), new Vector3(20, 9.5f, 18), new Vector3(17, 11.5f, 21), new Vector3(21, 14, 22));

            World.Box(root, new Vector3(0, -9, 0), new Vector3(3, 0.4f, 3), dark);
            info.secrets.Add(new Vector3(0, -8, 0));
            info.secrets.Add(core + Vector3.up * 3.4f);
            info.secrets.Add(new Vector3(-23, 20, -23));
            for (int i = 0; i < 14; i++)
                info.coins.Add(Quaternion.Euler(0, i * 25.7f, 0) * Vector3.forward * 4.5f + Vector3.up * (0.9f + (i % 4)));
        }

        static Vector3 Random(System.Random r)
        {
            return new Vector3(Maps.Range(r, -1, 1), Maps.Range(r, -1, 1), Maps.Range(r, -1, 1)).normalized;
        }

        static void Hide(GameObject wall) { wall.GetComponent<MeshRenderer>().enabled = false; }

        static void Ring(Transform root, Vector3 centre, Quaternion turn, float radius, int parts, float thick, Color color, bool solid = true)
        {
            for (int i = 0; i < parts; i++)
            {
                float a = i * Mathf.PI * 2 / parts, b = (i + 1) * Mathf.PI * 2 / parts;
                World.Beam(root, centre + turn * new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius),
                    centre + turn * new Vector3(Mathf.Cos(b) * radius, 0, Mathf.Sin(b) * radius), thick, color, solid);
            }
        }
    }
}
