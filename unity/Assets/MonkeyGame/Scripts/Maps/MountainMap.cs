using UnityEngine;

namespace Branchbound
{
    /// <summary>Snow valley: a climbable summit, a rope bridge, an ice lake, a log cabin and an ice cave.</summary>
    public static class MountainMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color snow = World.Hex(0xf2f7ff), stone = World.Hex(0x5f6a85), dark = World.Hex(0x454d66), ice = World.Hex(0x9fe0f5),
                pine = World.Hex(0x1f5e4c), log = World.Hex(0x7a4f2f), warm = World.Hex(0xffc766), rope = World.Hex(0x8a6a44);
            info.sky = World.Hex(0xb9d3f0);
            info.fogDensity = 0.012f;
            info.spawn = new Vector3(0, 1.2f, -6);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), snow);
            Maps.Walls(root, 32, 14, stone);
            for (int i = 0; i < 14; i++)   // far-off peaks
            {
                var d = Quaternion.Euler(0, i * 26 + 8, 0) * Vector3.forward * Maps.Range(r, 55, 68);
                float h = Maps.Range(r, 24, 40);
                Scenery.Cone(root, d, 15, h, dark, 8, false);
                Scenery.Cone(root, d + Vector3.up * h * 0.62f, 15 * 0.42f, h * 0.4f, snow, 4, false);
            }

            // The Summit: rocky terraces with handholds up to the flag.
            var peak = new Vector3(0, 0, 16);
            for (int i = 0; i < 7; i++)
            {
                float size = 17 - i * 2.2f, y = i * 1.7f, turn = i * 9;
                World.Box(root, peak + new Vector3(0, y + 0.75f, 0), new Vector3(size, 1.5f, size), i % 2 == 0 ? stone : dark, true, turn);
                World.Box(root, peak + new Vector3(0, y + 1.6f, 0), new Vector3(size + 0.25f, 0.2f, size + 0.25f), snow, true, turn);
                for (int k = 0; k < 4; k++)
                    World.Box(root, peak + Quaternion.Euler(0, turn + k * 90, 0) * new Vector3(Maps.Range(r, -size / 3, size / 3), y + 0.8f, -size / 2 - 0.2f),
                        new Vector3(0.8f, 0.22f, 0.55f), log, true, turn + k * 90);
            }
            World.Beam(root, peak + Vector3.up * 11.9f, peak + Vector3.up * 14.6f, 0.08f, log);
            World.Box(root, peak + new Vector3(0.7f, 14.1f, 0), new Vector3(1.3f, 0.8f, 0.06f), World.Hex(0xffd93b), false, 0, 0.3f);

            // Rope bridge from the summit to a stone pillar with a lookout.
            var pillar = new Vector3(20, 0, 16);
            World.Beam(root, pillar, pillar + Vector3.up * 6.8f, 1.9f, stone);
            World.Beam(root, pillar + Vector3.up * 6.8f, pillar + Vector3.up * 7.1f, 2.3f, snow);
            Scenery.Bridge(root, peak + new Vector3(5.6f, 6.95f, 0), pillar + new Vector3(-2.2f, 7, 0), log, rope);

            // Ice lake (slippery).
            World.Box(root, new Vector3(-16, 0.05f, -4), new Vector3(14, 0.1f, 14), ice, true, 0, 0.12f).AddComponent<Surface>().slip = 0.95f;
            for (int i = 0; i < 16; i++)
                World.Ball(root, new Vector3(-16, 0, -4) + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 8.4f,
                    Vector3.one * Maps.Range(r, 1.1f, 2), snow);

            // Log cabin with a warm window and a climbable roof.
            var cabin = new Vector3(-19, 0, -21);
            for (int i = 0; i < 6; i++)
            {
                float y = 0.25f + i * 0.48f;
                World.Beam(root, cabin + new Vector3(-3, y, -2.5f), cabin + new Vector3(3, y, -2.5f), 0.25f, log);
                World.Beam(root, cabin + new Vector3(-3, y, -2.5f), cabin + new Vector3(-3, y, 2.5f), 0.25f, log);
                World.Beam(root, cabin + new Vector3(3, y, -2.5f), cabin + new Vector3(3, y, 2.5f), 0.25f, log);
                World.Beam(root, cabin + new Vector3(-3, y, 2.5f), cabin + new Vector3(-1, y, 2.5f), 0.25f, log);
                World.Beam(root, cabin + new Vector3(1, y, 2.5f), cabin + new Vector3(3, y, 2.5f), 0.25f, log);
            }
            World.Box(root, cabin + new Vector3(0, 3.15f, 0), new Vector3(7, 0.3f, 6), dark);
            World.Box(root, cabin + new Vector3(0, 3.4f, 0), new Vector3(7.2f, 0.2f, 6.2f), snow);
            World.Box(root, cabin + new Vector3(2, 4.2f, -1.5f), new Vector3(0.9f, 1.4f, 0.9f), stone);
            World.Box(root, cabin + new Vector3(2.05f, 1.5f, 2.78f), new Vector3(0.9f, 0.7f, 0.05f), warm, false, 0, 0.9f);
            World.Ball(root, cabin + new Vector3(0, 0.5f, -1.6f), new Vector3(1, 0.8f, 0.6f), World.Hex(0xff8a2b), false, 1f);   // fireplace

            // Ice cave with crystals.
            var cave = new Vector3(21, 0, -13);
            World.Box(root, cave + new Vector3(-2.6f, 1.6f, 0), new Vector3(0.9f, 3.2f, 16), dark);
            World.Box(root, cave + new Vector3(2.6f, 1.6f, -4), new Vector3(0.9f, 3.2f, 8), dark);
            World.Box(root, cave + new Vector3(2.6f, 1.6f, 6), new Vector3(0.9f, 3.2f, 4), dark);
            World.Box(root, cave + new Vector3(0, 3.6f, 0), new Vector3(6.2f, 0.9f, 16), stone);
            World.Box(root, cave + new Vector3(6, 1.6f, 2), new Vector3(0.9f, 3.2f, 4.9f), dark);
            World.Box(root, cave + new Vector3(4.3f, 3.6f, 2), new Vector3(3.6f, 0.9f, 4.9f), stone);
            World.Box(root, cave + new Vector3(4.3f, 1.6f, 4.6f), new Vector3(3.6f, 3.2f, 0.5f), ice);
            World.Box(root, cave + new Vector3(4.3f, 1.6f, -0.3f), new Vector3(3.6f, 3.2f, 0.4f), ice);
            for (int i = 0; i < 16; i++)
            {
                var p = cave + new Vector3(Maps.Range(r, -1.8f, 1.8f), 2.9f, -7.5f + i);
                World.Box(root, p, new Vector3(0.14f, Maps.Range(r, 0.3f, 0.8f), 0.14f), i % 3 == 0 ? World.Hex(0xc8a0ff) : ice, false, 45, 0.8f);
            }

            // Snowmen.
            foreach (var p in new[] { new Vector3(-6, 0, -16), new Vector3(9, 0, -5), new Vector3(-12, 0, 24) })
            {
                World.Ball(root, p + Vector3.up * 0.6f, Vector3.one * 1.3f, snow);
                World.Ball(root, p + Vector3.up * 1.5f, Vector3.one * 0.9f, snow);
                World.Ball(root, p + Vector3.up * 2.1f, Vector3.one * 0.6f, snow);
                World.Box(root, p + new Vector3(0, 2.1f, 0.38f), new Vector3(0.1f, 0.1f, 0.3f), World.Hex(0xff8a2b), false);
                for (int s = -1; s <= 1; s += 2)
                    World.Ball(root, p + new Vector3(s * 0.12f, 2.22f, 0.27f), Vector3.one * 0.08f, World.Hex(0x1d1a22), false);
            }

            // Pine woods.
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(Maps.Range(r, -29, 29), 0, Maps.Range(r, -29, 29));
                bool clear = (p - new Vector3(0, 0, -6)).magnitude < 7 || (Mathf.Abs(p.x) < 12 && p.z > 4) || p.x > 13
                    || (p.x < -6 && p.z > -14) || (p.x < -12 && p.z < -15);
                if (clear) continue;
                World.Beam(root, p, p + Vector3.up * 2, 0.3f, log);
                for (int c = 0; c < 3; c++)
                    Scenery.Cone(root, p + Vector3.up * (1.6f + c * 1.3f), 1.7f - c * 0.4f, 1.7f, pine, 3);
                Scenery.Cone(root, p + Vector3.up * 5.5f, 0.45f, 0.7f, snow, 3, false);
            }
            for (int i = 0; i < 130; i++)   // hanging snowflakes
                World.Box(root, new Vector3(Maps.Range(r, -30, 30), Maps.Range(r, 1.5f, 16), Maps.Range(r, -30, 30)),
                    Vector3.one * 0.06f, snow, false, 45, 0.8f);

            Maps.Course(root, info, ice, stone, 0,
                new Vector3(-17, 0.6f, 13), new Vector3(-19, 1.3f, 15), new Vector3(-22, 2f, 15), new Vector3(-23, 2.7f, 18),
                new Vector3(-21, 3.4f, 20.5f), new Vector3(-18, 4.1f, 21), new Vector3(-17, 4.9f, 24), new Vector3(-20, 5.7f, 26));

            info.secrets.Add(cave + new Vector3(4.3f, 0.6f, 2));
            info.secrets.Add(pillar + Vector3.up * 8);
            info.secrets.Add(peak + new Vector3(0.8f, 12.6f, 0.8f));
            Maps.Coins(info, r, 14, 26, 0.7f);
        }
    }
}
