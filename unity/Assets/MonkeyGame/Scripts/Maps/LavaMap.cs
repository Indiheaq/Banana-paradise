using UnityEngine;

namespace Branchbound
{
    public static class LavaMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color lava = World.Hex(0xff6a13), basalt = World.Hex(0x3a3038), top = World.Hex(0x6d5a62), ember = World.Hex(0xffc23d);
            info.sky = World.Hex(0x46222b);
            info.ambient = World.Hex(0x7a5258);
            info.sun = World.Hex(0xffb07a);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), lava, true, 0, 0.7f).AddComponent<Surface>().hazard = true;
            Maps.Walls(root, 32, 12, basalt);

            // Safe spawn island.
            World.Box(root, new Vector3(0, 0.3f, 0), new Vector3(9, 1, 9), top);
            info.spawn = new Vector3(0, 2f, 0);

            // Jittered grid of pillars covering the lake, close enough to hop between.
            for (int x = -24; x <= 24; x += 4)
            for (int z = -24; z <= 24; z += 4)
            {
                if (Mathf.Abs(x) <= 4 && Mathf.Abs(z) <= 4) continue;
                if (x >= 12 && z >= 12) continue;     // volcano
                if (x <= -12 && z <= -12) continue;   // course
                float h = Maps.Range(r, 0.8f, 2.6f), w = Maps.Range(r, 1.6f, 2.6f);
                var p = new Vector3(x + Maps.Range(r, -0.7f, 0.7f), 0, z + Maps.Range(r, -0.7f, 0.7f));
                World.Box(root, p + Vector3.up * h / 2, new Vector3(w, h, w), basalt, true, Maps.Range(r, 0, 90));
                World.Box(root, p + Vector3.up * (h + 0.05f), new Vector3(w * 0.9f, 0.1f, w * 0.9f), top);
            }

            // Volcano with climbing knobs and a deadly crater.
            var v = new Vector3(19, 0, 19);
            for (int i = 0; i < 6; i++)
                World.Beam(root, v + Vector3.up * i * 1.5f, v + Vector3.up * (i + 1) * 1.5f, 7f - i, basalt);
            var crater = World.Beam(root, v + Vector3.up * 9f, v + Vector3.up * 9.1f, 1.4f, lava);
            crater.AddComponent<Surface>().hazard = true;
            for (int i = 0; i < 20; i++)
            {
                Vector3 dir = Quaternion.Euler(0, 180 + i * 9, 0) * Vector3.forward;
                World.Box(root, v + dir * (7.1f - Mathf.Floor(i * 0.4f / 1.5f)) + Vector3.up * (0.8f + i * 0.4f),
                    new Vector3(0.8f, 0.2f, 0.8f), top, true, i * 9);
            }
            for (int i = 0; i < 8; i++)
                World.Ball(root, v + new Vector3(Maps.Range(r, -1, 1), 9.6f + i * 0.5f, Maps.Range(r, -1, 1)), Vector3.one * 0.3f, ember, false, 1f);

            // Steam vents throw you upward.
            foreach (var p in new[] { new Vector3(-12, 0.6f, 12), new Vector3(14, 0.6f, -14) })
                World.Box(root, p, new Vector3(2, 1.2f, 2), ember, true, 0, 0.5f).AddComponent<Surface>().bounce = 8.5f;

            Maps.Course(root, info, ember, basalt, 0,
                new Vector3(-13, 1.6f, -13), new Vector3(-15.5f, 2.2f, -14), new Vector3(-17, 2.8f, -17), new Vector3(-20, 3.4f, -17),
                new Vector3(-22, 4f, -20), new Vector3(-20, 4.6f, -23), new Vector3(-23, 5.3f, -25), new Vector3(-26, 6f, -26));

            // Secret grotto against the west wall.
            var g = new Vector3(-28.5f, 0, 6);
            World.Box(root, g + new Vector3(0, 1.2f, 0), new Vector3(4, 0.4f, 5), top);
            World.Box(root, g + new Vector3(0, 4f, 0), new Vector3(4, 0.4f, 5), basalt);
            World.Box(root, g + new Vector3(1.8f, 2.9f, 1), new Vector3(0.4f, 1.8f, 3), basalt);

            info.secrets.Add(g + new Vector3(-1, 2f, 1.5f));
            info.secrets.Add(new Vector3(26, 1f, 2));
            World.Box(root, new Vector3(26, 0.3f, 2), new Vector3(1, 0.4f, 1), basalt);
            info.secrets.Add(v + new Vector3(0, 10.5f, 2.2f));
            World.Box(root, v + new Vector3(0, 9.3f, 2.2f), new Vector3(1.2f, 0.6f, 1.2f), top);
            Maps.Coins(info, r, 14, 22, 3.4f);
        }
    }
}
