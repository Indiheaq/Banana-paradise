using UnityEngine;

namespace Branchbound
{
    /// <summary>Giant jungle: a great tree in the middle, a treehouse village, vines, a waterfall and a glow cave.</summary>
    public static class ForestMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color grass = World.Hex(0x3f8a39), moss = World.Hex(0x2f6f34), bark = World.Hex(0x6b4528), plank = World.Hex(0xb98a52),
                rock = World.Hex(0x66706a), water = World.Hex(0x49b7e8), foam = World.Hex(0xe8fbff), vine = World.Hex(0x4f7d2a);
            Color[] leaves = { World.Hex(0x1f7a42), World.Hex(0x35a04a), World.Hex(0x74bd3c) };
            info.sky = World.Hex(0xaee3f0);
            info.fogDensity = 0.011f;
            info.spawn = new Vector3(0, 1.2f, -9);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), grass);
            Maps.Walls(root, 32, 12, moss);
            for (int i = 0; i < 60; i++)   // leafy tops along the walls hide their edges
            {
                float along = Maps.Range(r, -31, 31);
                Vector3 p = i % 4 == 0 ? new Vector3(-31, 12, along) : i % 4 == 1 ? new Vector3(31, 12, along)
                    : i % 4 == 2 ? new Vector3(along, 12, -31) : new Vector3(along, 12, 31);
                World.Ball(root, p, Vector3.one * Maps.Range(r, 3, 5.5f), leaves[i % 3], false);
            }

            // The Great Tree: spiral branches all the way up to a crow's nest.
            var great = new Vector3(0, 0, 4);
            World.Beam(root, great, great + Vector3.up * 16, 2.1f, bark);
            for (int i = 0; i < 6; i++)   // roots
            {
                Vector3 d = Quaternion.Euler(0, i * 60 + 20, 0) * Vector3.forward;
                World.Beam(root, great + d * 4.2f, great + d * 1.6f + Vector3.up * 1.8f, 0.35f, bark);
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 d = Quaternion.Euler(0, i * 43, 0) * Vector3.forward;
                Vector3 at = great + Vector3.up * (0.9f + i * 0.82f);
                World.Beam(root, at + d * 1.8f, at + d * 3.4f, 0.22f, bark);
                if (i % 3 == 2) World.Ball(root, at + d * 3.6f + Vector3.up * 0.15f, new Vector3(1.6f, 0.45f, 1.6f), leaves[i % 3], false);
            }
            World.Beam(root, great + Vector3.up * 16, great + Vector3.up * 16.35f, 3.4f, plank);
            for (int i = 0; i < 9; i++)
                World.Ball(root, great + Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 3.6f + Vector3.up * (19 + i % 3),
                    Vector3.one * Maps.Range(r, 3.2f, 4.6f), leaves[i % 3], false);

            // Treehouse village joined by rope bridges.
            var houses = new[] { new Vector3(-18, 5, 6), new Vector3(-16, 6, 20), new Vector3(-2, 7, 24) };
            foreach (var h in houses)
            {
                World.Beam(root, new Vector3(h.x, 0, h.z), h + Vector3.down * 0.3f, 0.65f, bark);
                World.Box(root, h + Vector3.down * 0.15f, new Vector3(4.6f, 0.3f, 4.6f), plank);
                for (int s = -1; s <= 1; s += 2)
                    for (int t = -1; t <= 1; t += 2)
                        World.Beam(root, h + new Vector3(s * 1.5f, 0, t * 1.5f), h + new Vector3(s * 1.5f, 2.2f, t * 1.5f), 0.1f, bark);
                Scenery.Cone(root, h + Vector3.up * 2.2f, 2.7f, 1.6f, World.Hex(0xc9a45c), 4);
                World.Ball(root, h + new Vector3(0, 1.9f, 0), Vector3.one * 0.3f, World.Hex(0xffd766), false, 1f);
                for (int i = 0; i < 5; i++)   // ladder rungs up the trunk
                    World.Beam(root, new Vector3(h.x - 0.7f, 0.8f + i, h.z - 0.75f), new Vector3(h.x + 0.7f, 0.8f + i, h.z - 0.75f), 0.08f, plank);
            }
            Scenery.Bridge(root, houses[0] + new Vector3(0.3f, 0, 2.4f), houses[1] + new Vector3(-0.3f, 0, -2.4f), plank, vine);
            Scenery.Bridge(root, houses[1] + new Vector3(2.4f, 0, 0.6f), houses[2] + new Vector3(-2.4f, 0, -0.6f), plank, vine);
            Scenery.Bridge(root, houses[2] + new Vector3(0, 0, -2.4f), great + new Vector3(0, 7, 3), plank, vine);

            // Vine swing alley.
            for (int i = 0; i < 9; i++)
            {
                var top = new Vector3(9 + i % 3 * 2.4f, 9, -2 - i * 1.5f);
                World.Beam(root, top + Vector3.left * 1.4f, top + Vector3.right * 1.4f, 0.22f, bark);
                World.Beam(root, top, new Vector3(top.x, 1.4f + i % 4 * 0.5f, top.z), 0.07f, vine);
                World.Ball(root, top + Vector3.up * 0.3f, new Vector3(2.4f, 0.7f, 2.4f), leaves[i % 3], false);
            }

            // Waterfall and pool on the east wall, with a hidden nook behind the water.
            World.Box(root, new Vector3(29.5f, 4, 6), new Vector3(3, 8, 9), rock);
            World.Box(root, new Vector3(26.8f, 5.6f, 6), new Vector3(2.4f, 0.6f, 6), rock);
            for (int i = 0; i < 7; i++)
                World.Box(root, new Vector3(25.8f, 2.8f, 3.6f + i * 0.8f), new Vector3(0.12f, 5.4f, 0.55f), i % 2 == 0 ? water : foam, false, 0, 0.45f);
            World.Box(root, new Vector3(22, 0.04f, 6), new Vector3(9, 0.08f, 10), water, false, 0, 0.2f);
            for (int i = 0; i < 9; i++)
                World.Ball(root, new Vector3(25.8f + Maps.Range(r, -0.6f, 0.6f), 0.25f, 3 + i * 0.75f), Vector3.one * Maps.Range(r, 0.5f, 1), foam, false, 0.5f);

            // Glow cave in the south-west.
            var cave = new Vector3(-21, 0, -21);
            World.Box(root, cave + new Vector3(0, 3.6f, 0), new Vector3(12, 1.2f, 12), rock);
            World.Box(root, cave + new Vector3(-5.6f, 1.5f, 0), new Vector3(1, 3.2f, 12), rock);
            World.Box(root, cave + new Vector3(0, 1.5f, -5.6f), new Vector3(12, 3.2f, 1), rock);
            World.Box(root, cave + new Vector3(5.6f, 1.5f, -2.8f), new Vector3(1, 3.2f, 6.4f), rock);
            World.Box(root, cave + new Vector3(-2.8f, 1.5f, 5.6f), new Vector3(6.4f, 3.2f, 1), rock);
            World.Box(root, cave + new Vector3(-2.2f, 1.5f, -1), new Vector3(0.9f, 3.2f, 5), rock);
            Color[] glow = { World.Hex(0x66ffe0), World.Hex(0xc27bff), World.Hex(0x7fd4ff) };
            for (int i = 0; i < 14; i++)
            {
                var p = cave + new Vector3(Maps.Range(r, -4.8f, 4.8f), 0, Maps.Range(r, -4.8f, 4.8f));
                Scenery.Cone(root, p, 0.18f, Maps.Range(r, 0.4f, 1.1f), glow[i % 3], 3, false);
                World.Ball(root, p + Vector3.up * 2.9f, Vector3.one * 0.22f, glow[(i + 1) % 3], false, 1f);
            }

            // Bouncy mushrooms.
            foreach (var p in new[] { new Vector3(-8, 0, -4), new Vector3(8, 0, 13), new Vector3(-24, 0, 12), new Vector3(20, 0, -20) })
            {
                World.Beam(root, p, p + Vector3.up * 0.7f, 0.32f, World.Hex(0xf1e3c6));
                World.Ball(root, p + Vector3.up * 0.85f, new Vector3(2.2f, 0.65f, 2.2f), World.Hex(0xe0443e)).AddComponent<Surface>().bounce = 7.5f;
                for (int i = 0; i < 5; i++)
                    World.Ball(root, p + Quaternion.Euler(0, i * 72, 0) * new Vector3(0, 1.1f, 0.6f), new Vector3(0.28f, 0.08f, 0.28f), foam, false);
            }

            // Outer trees, ferns and flowers.
            for (int i = 0; i < 46; i++)
            {
                var p = new Vector3(Maps.Range(r, -29, 29), 0, Maps.Range(r, -29, 29));
                bool clear = p.magnitude < 13 || (p.x > 6 && p.z > 9) || (p.x < -10 && p.z < -10) || (p.x < 4 && p.z > 1 && p.x > -24)
                    || (p.x > 6 && p.x < 18 && p.z < 1 && p.z > -16) || (p.x > 16 && p.z > -1 && p.z < 13);
                if (clear) continue;
                float height = Maps.Range(r, 6, 11);
                World.Beam(root, p, p + Vector3.up * height, Maps.Range(r, 0.35f, 0.7f), bark);
                for (int b = 0; b < 3; b++)
                {
                    Vector3 from = p + Vector3.up * Maps.Range(r, 1.5f, height - 1);
                    Vector3 to = from + Quaternion.Euler(0, Maps.Range(r, 0, 360), 0) * Vector3.forward * Maps.Range(r, 1.8f, 3) + Vector3.up * 0.4f;
                    World.Beam(root, from, to, 0.15f, bark);
                    World.Ball(root, to + Vector3.up * 0.2f, new Vector3(1.3f, 0.5f, 1.3f), leaves[b], false);
                }
                for (int c = 0; c < 3; c++)
                    World.Ball(root, p + new Vector3(Maps.Range(r, -1, 1), height + c * 0.7f, Maps.Range(r, -1, 1)),
                        Vector3.one * Maps.Range(r, 2.4f, 3.8f), leaves[c], false);
            }
            Color[] petals = { World.Hex(0xff6fb5), World.Hex(0xffd93b), World.Hex(0xff8a3d), foam };
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(Maps.Range(r, -28, 28), 0, Maps.Range(r, -28, 28));
                World.Ball(root, p + Vector3.up * 0.12f, new Vector3(0.22f, 0.2f, 0.22f), petals[i % 4], false);
                World.Ball(root, p + new Vector3(0.6f, 0.15f, 0.3f), new Vector3(0.9f, 0.35f, 0.9f), leaves[i % 3], false);
            }

            Maps.Course(root, info, plank, bark, 0,
                new Vector3(11, 0.6f, 11), new Vector3(13, 1.2f, 13), new Vector3(15, 1.8f, 12), new Vector3(17.5f, 2.5f, 13),
                new Vector3(19, 3.1f, 16), new Vector3(17, 3.8f, 18.5f), new Vector3(19, 4.5f, 21), new Vector3(22, 5.2f, 22));

            info.secrets.Add(cave + new Vector3(-4, 0.6f, -1));
            info.secrets.Add(great + Vector3.up * 17.2f);
            info.secrets.Add(new Vector3(27, 0.6f, 6));   // behind the waterfall
            Maps.Coins(info, r, 14, 24, 0.7f);
        }
    }
}
