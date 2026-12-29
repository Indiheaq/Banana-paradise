using UnityEngine;

namespace Branchbound
{
    public static class CityMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color road = World.Hex(0x3b3f4a), trim = World.Hex(0xf2ead8), glass = World.Hex(0xffe08a), metal = World.Hex(0x7d8a99);
            Color[] walls = { World.Hex(0xe0715c), World.Hex(0x5c8fe0), World.Hex(0x54b59a), World.Hex(0xc77fd1), World.Hex(0xe6a84a) };
            info.sky = World.Hex(0xf7b98b);
            info.sun = World.Hex(0xffd2a1);
            info.sunAngles = new Vector3(32, -50, 0);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), road);
            Maps.Walls(root, 32, 12, World.Hex(0x57506b));
            for (int i = -28; i <= 28; i += 4) World.Box(root, new Vector3(i, 0.01f, 0), new Vector3(2, 0.02f, 0.2f), trim, false);

            for (int gx = -2; gx <= 2; gx++)
            for (int gz = -2; gz <= 2; gz++)
            {
                if ((gx == 0 && gz == 0) || (gx == 2 && gz == 2) || (gx == -2 && gz == -2)) continue;
                var p = new Vector3(gx * 11, 0, gz * 11);
                float h = Maps.Range(r, 3, 8), w = Maps.Range(r, 4.5f, 6.5f);
                Color c = walls[r.Next(walls.Length)];
                World.Box(root, p + Vector3.up * h / 2, new Vector3(w, h, w), c);
                World.Box(root, p + Vector3.up * (h + 0.1f), new Vector3(w + 0.5f, 0.2f, w + 0.5f), trim);
                for (float y = 1.4f; y < h - 0.5f; y += 1.5f)
                {
                    World.Box(root, p + new Vector3(0, y - 0.55f, -w / 2 - 0.25f), new Vector3(w * 0.8f, 0.15f, 0.5f), trim);
                    for (float x = -w / 2 + 0.9f; x < w / 2 - 0.5f; x += 1.3f)
                    {
                        World.Box(root, p + new Vector3(x, y, -w / 2 - 0.02f), new Vector3(0.6f, 0.7f, 0.04f), glass, false, 0, 0.35f);
                        World.Box(root, p + new Vector3(x, y, w / 2 + 0.02f), new Vector3(0.6f, 0.7f, 0.04f), glass, false, 0, 0.35f);
                    }
                }
                World.Beam(root, p + new Vector3(w / 2 + 0.2f, 0, 0), p + new Vector3(w / 2 + 0.2f, h, 0), 0.12f, metal);   // drainpipe
            }

            // Rooftop cables to swing along.
            World.Beam(root, new Vector3(-8, 4.5f, 11), new Vector3(8, 4.5f, 11), 0.08f, metal);
            World.Beam(root, new Vector3(11, 4f, -8), new Vector3(11, 4f, 8), 0.08f, metal);

            // Trampoline awnings.
            foreach (var p in new[] { new Vector3(5.5f, 0.5f, -5.5f), new Vector3(-16, 0.5f, 5) })
                World.Box(root, p, new Vector3(2.5f, 0.4f, 2.5f), World.Hex(0xff4f7b)).AddComponent<Surface>().bounce = 7.5f;

            // Hidden speakeasy: a hollow building with a low back entrance.
            var h2 = new Vector3(-22, 0, -22);
            World.Box(root, h2 + new Vector3(0, 3.2f, 0), new Vector3(7, 0.4f, 7), trim);
            World.Box(root, h2 + new Vector3(-3.3f, 1.5f, 0), new Vector3(0.4f, 3, 7), walls[3]);
            World.Box(root, h2 + new Vector3(3.3f, 1.5f, 0), new Vector3(0.4f, 3, 7), walls[3]);
            World.Box(root, h2 + new Vector3(0, 1.5f, 3.3f), new Vector3(6.2f, 3, 0.4f), walls[3]);
            World.Box(root, h2 + new Vector3(0, 2.1f, -3.3f), new Vector3(6.2f, 1.8f, 0.4f), walls[3]);

            // Water tower.
            var t = new Vector3(-22, 0, 22);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                World.Beam(root, t + new Vector3(sx, 0, sz), t + new Vector3(sx, 7, sz), 0.15f, metal);
            for (int i = 1; i < 7; i++) World.Beam(root, t + new Vector3(-1, i, -1), t + new Vector3(1, i, -1), 0.08f, metal);
            World.Beam(root, t + Vector3.up * 7, t + Vector3.up * 9.5f, 1.8f, walls[4]);

            Maps.Course(root, info, trim, metal, 0,
                new Vector3(19, 0.7f, 17), new Vector3(21, 1.4f, 19), new Vector3(23.5f, 2.1f, 19), new Vector3(25, 2.8f, 22),
                new Vector3(23, 3.5f, 24.5f), new Vector3(20, 4.2f, 25), new Vector3(18, 5f, 22.5f), new Vector3(20, 5.8f, 20));

            info.secrets.Add(h2 + new Vector3(2, 0.6f, 2));
            info.secrets.Add(t + Vector3.up * 10.2f);
            info.secrets.Add(new Vector3(29, 0.6f, -29));
            World.Box(root, new Vector3(27, 1, -28.5f), new Vector3(0.6f, 2, 4), metal);
            Maps.Coins(info, r, 14, 28, 0.7f);
        }
    }
}
