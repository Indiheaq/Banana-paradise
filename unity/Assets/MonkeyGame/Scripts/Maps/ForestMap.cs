using UnityEngine;

namespace Branchbound
{
    public static class ForestMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color grass = World.Hex(0x4f9a43), bark = World.Hex(0x6b4528), rock = World.Hex(0x6f7680);
            Color[] leaves = { World.Hex(0x2f8f4e), World.Hex(0x46a94a), World.Hex(0x7fbf3f) };
            info.sky = World.Hex(0xa9dcf5);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), grass);
            Maps.Walls(root, 32, 9, rock);

            for (int i = 0; i < 34; i++)
            {
                var p = new Vector3(Maps.Range(r, -28, 28), 0, Maps.Range(r, -28, 28));
                if (p.magnitude < 8 || (p.x > 9 && p.z > 9) || (p.x < -10 && p.z < -10)) continue;   // spawn, course, cave
                float height = Maps.Range(r, 5, 10), radius = Maps.Range(r, 0.35f, 0.8f);
                World.Beam(root, p, p + Vector3.up * height, radius, bark);
                for (int b = 0; b < 4; b++)
                {
                    Vector3 from = p + Vector3.up * Maps.Range(r, 1.5f, height - 1);
                    Vector3 dir = Quaternion.Euler(0, Maps.Range(r, 0, 360), 0) * Vector3.forward;
                    Vector3 to = from + dir * Maps.Range(r, 1.8f, 3.5f) + Vector3.up * Maps.Range(r, -0.2f, 0.8f);
                    World.Beam(root, from, to, 0.16f, bark);
                    World.Ball(root, to + Vector3.up * 0.2f, new Vector3(1.2f, 0.5f, 1.2f), leaves[b % 3], false);
                }
                for (int c = 0; c < 3; c++)
                    World.Ball(root, p + new Vector3(Maps.Range(r, -1, 1), height + c * 0.7f, Maps.Range(r, -1, 1)),
                        Vector3.one * Maps.Range(r, 2.2f, 3.6f), leaves[c], false);
            }

            // Cave in the south-west corner.
            var cave = new Vector3(-19, 0, -19);
            World.Box(root, cave + new Vector3(0, 3.4f, 0), new Vector3(11, 1, 11), rock);
            World.Box(root, cave + new Vector3(-5.2f, 1.5f, 0), new Vector3(1, 3, 11), rock);
            World.Box(root, cave + new Vector3(0, 1.5f, -5.2f), new Vector3(11, 3, 1), rock);
            World.Box(root, cave + new Vector3(5.2f, 1.5f, -2.5f), new Vector3(1, 3, 6), rock);
            World.Box(root, cave + new Vector3(-2.5f, 1.5f, 5.2f), new Vector3(6, 3, 1), rock);
            World.Box(root, cave + new Vector3(-2, 1.5f, -1), new Vector3(0.8f, 3, 5), rock);   // hides the secret nook
            for (int i = 0; i < 6; i++)
                World.Ball(root, cave + new Vector3(Maps.Range(r, -4, 4), 2.8f, Maps.Range(r, -4, 4)), Vector3.one * 0.25f,
                    World.Hex(0x66ffe0), false, 1f);

            // Bouncy mushrooms.
            foreach (var p in new[] { new Vector3(-9, 0, 8), new Vector3(14, 0, -7), new Vector3(-22, 0, 16) })
            {
                World.Beam(root, p, p + Vector3.up * 0.7f, 0.3f, World.Hex(0xf1e3c6));
                var cap = World.Ball(root, p + Vector3.up * 0.85f, new Vector3(2, 0.6f, 2), World.Hex(0xe0443e));
                cap.AddComponent<Surface>().bounce = 7f;
            }

            // Giant tree with a climbable trunk and a hidden treetop nest.
            var giant = new Vector3(-16, 0, 14);
            World.Beam(root, giant, giant + Vector3.up * 13, 1.6f, bark);
            for (int i = 0; i < 14; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 47, 0) * Vector3.forward;
                Vector3 at = giant + Vector3.up * (0.9f + i * 0.8f);
                World.Beam(root, at + dir * 1.3f, at + dir * 2.8f, 0.2f, bark);
            }
            World.Beam(root, giant + Vector3.up * 13, giant + Vector3.up * 13.3f, 2.6f, World.Hex(0xc9a45c));

            Maps.Course(root, info, World.Hex(0xd9b36a), bark, 0,
                new Vector3(11, 0.6f, 11), new Vector3(13, 1.2f, 13), new Vector3(15, 1.8f, 12), new Vector3(17.5f, 2.5f, 13),
                new Vector3(19, 3.1f, 16), new Vector3(17, 3.8f, 18.5f), new Vector3(19, 4.5f, 21), new Vector3(22, 5.2f, 22));

            info.secrets.Add(cave + new Vector3(-4, 0.6f, -1));
            info.secrets.Add(giant + Vector3.up * 14f);
            info.secrets.Add(new Vector3(30, 0.6f, -30));
            World.Box(root, new Vector3(27.5f, 1.2f, -29), new Vector3(0.6f, 2.4f, 4), rock);
            Maps.Coins(info, r, 14, 24, 0.7f);
        }
    }
}
