using UnityEngine;

namespace Branchbound
{
    public static class SpaceMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color hull = World.Hex(0xbfc6dc), dark = World.Hex(0x4a4f73), neon = World.Hex(0x39f0d0), rock = World.Hex(0x8b6f8f);
            info.gravity = 2.8f;
            info.killY = -18f;
            info.fogDensity = 0f;
            info.sky = World.Hex(0x0c0b22);
            info.ambient = World.Hex(0x6a6e96);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(14, 1, 14), hull);
            for (int s = -1; s <= 1; s += 2)
                World.Box(root, new Vector3(s * 6.8f, 0.05f, 0), new Vector3(0.3f, 0.1f, 14), neon, false, 0, 1f);

            for (int i = 0; i < 46; i++)
            {
                float angle = i * 137.5f, dist = 9 + (i % 5) * 4.2f;
                var p = Quaternion.Euler(0, angle, 0) * Vector3.forward * dist + Vector3.up * Maps.Range(r, -3, 9);
                if (p.x > 8 && p.z > 8) continue;   // keep the course clear
                if (i % 3 == 0)
                    World.Ball(root, p, new Vector3(Maps.Range(r, 1.5f, 3.5f), Maps.Range(r, 1.2f, 2.5f), Maps.Range(r, 1.5f, 3.5f)), rock);
                else
                {
                    float w = Maps.Range(r, 1.6f, 3.5f);
                    World.Box(root, p, new Vector3(w, 0.4f, w), i % 2 == 0 ? hull : dark, true, Maps.Range(r, 0, 90));
                    World.Box(root, p + Vector3.down * 0.3f, new Vector3(0.4f, 0.2f, 0.4f), neon, false, 0, 1f);
                }
            }
            for (int i = 0; i < 160; i++)   // stars
            {
                var d = new Vector3(Maps.Range(r, -1, 1), Maps.Range(r, -1, 1), Maps.Range(r, -1, 1)).normalized;
                World.Box(root, d * 90, Vector3.one * Maps.Range(r, 0.2f, 0.6f), Color.white, false, 0, 1f);
            }
            World.Ball(root, new Vector3(-45, 18, 50), Vector3.one * 24, World.Hex(0xe08a5a), false, 0.25f);

            // Station module (hollow) with monkey bars.
            var m = new Vector3(0, 4, 24);
            World.Box(root, m + new Vector3(0, -1.8f, 0), new Vector3(6, 0.4f, 9), hull);
            World.Box(root, m + new Vector3(0, 1.8f, 0), new Vector3(6, 0.4f, 9), hull);
            World.Box(root, m + new Vector3(-3, 0, 0), new Vector3(0.4f, 3.2f, 9), dark);
            World.Box(root, m + new Vector3(3, 0, 0), new Vector3(0.4f, 3.2f, 9), dark);
            for (int i = -3; i <= 3; i++) World.Beam(root, m + new Vector3(-2.8f, 1.1f, i), m + new Vector3(2.8f, 1.1f, i), 0.08f, neon);

            foreach (var p in new[] { new Vector3(-5, 0.1f, 5), new Vector3(0, 0.1f, -5) })
                World.Box(root, p, new Vector3(1.6f, 0.2f, 1.6f), neon, true, 0, 0.8f).AddComponent<Surface>().bounce = 6f;

            Maps.Course(root, info, neon, dark, 100,   // baseY above every step: platforms float
                new Vector3(9, 1, 9), new Vector3(12, 2, 11), new Vector3(12, 3.2f, 15), new Vector3(16, 4.4f, 17),
                new Vector3(19, 5.6f, 15), new Vector3(21, 6.8f, 19), new Vector3(19, 8, 23), new Vector3(22, 9.5f, 26));

            World.Box(root, new Vector3(-30, 7, -30), new Vector3(3, 0.5f, 3), rock);
            World.Box(root, new Vector3(-20, 4, -20), new Vector3(1.5f, 0.3f, 1.5f), rock);
            info.secrets.Add(new Vector3(-30, 8, -30));
            info.secrets.Add(m + new Vector3(0, -1, 4));
            info.secrets.Add(new Vector3(0, -6, 0));
            World.Box(root, new Vector3(0, -7, 0), new Vector3(3, 0.4f, 3), dark);
            for (int i = 0; i < 12; i++)
                info.coins.Add(Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 5.5f + Vector3.up * (0.8f + (i % 3)));
        }
    }
}
