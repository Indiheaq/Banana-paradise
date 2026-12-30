using UnityEngine;

namespace Branchbound
{
    /// <summary>Sunny beach: palm trees, a lifeguard tower, a long pier, a shipwreck, umbrellas you can bounce on.</summary>
    public static class BeachMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color sand = World.Hex(0xf1d9a0), wet = World.Hex(0xd9bd83), sea = World.Hex(0x23b5d3), deep = World.Hex(0x1782b8),
                foam = World.Hex(0xf2fdff), trunk = World.Hex(0x9a6b3f), leaf = World.Hex(0x2f9e4f), plank = World.Hex(0xc59058),
                rock = World.Hex(0x8a8378), red = World.Hex(0xe5484d), white = World.Hex(0xf7f4ea);
            info.sky = World.Hex(0x9fdcff);
            info.sun = World.Hex(0xfff0c2);
            info.ambient = World.Hex(0xa3a9ad);
            info.fogDensity = 0.006f;
            info.spawn = new Vector3(0, 1.2f, -6);

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), sand);
            World.Box(root, new Vector3(0, 0.02f, 9), new Vector3(64, 0.04f, 3), wet, false);
            World.Box(root, new Vector3(0, 0.04f, 21), new Vector3(64, 0.04f, 21), sea, false, 0, 0.15f);
            World.Box(root, new Vector3(0, 0.06f, 28), new Vector3(64, 0.04f, 8), deep, false, 0, 0.1f);
            for (int i = 0; i < 70; i++)   // surf and ripples
                World.Box(root, new Vector3(Maps.Range(r, -31, 31), 0.09f, i < 24 ? 10.6f + Maps.Range(r, -0.3f, 0.3f) : Maps.Range(r, 12, 31)),
                    new Vector3(Maps.Range(r, 1, 3), 0.03f, 0.18f), foam, false, 0, 0.5f);
            Maps.Walls(root, 32, 8, World.Hex(0x7fc9e8));
            World.Ball(root, new Vector3(-30, 30, 75), Vector3.one * 14, World.Hex(0xffe27a), false, 1f);
            for (int i = 0; i < 9; i++)   // clouds
            {
                var c = new Vector3(-60 + i * 15, Maps.Range(r, 20, 30), Maps.Range(r, 40, 65));
                for (int k = -1; k <= 1; k++)
                    World.Ball(root, c + new Vector3(k * 3, k == 0 ? 0.8f : 0, 0), Vector3.one * (k == 0 ? 5 : 3.4f), white, false, 0.5f);
            }

            // Palm trees with leaning, climbable trunks.
            foreach (var at in new[] { new Vector3(-9, 0, 3), new Vector3(-14, 0, -6), new Vector3(8, 0, -11), new Vector3(17, 0, -5),
                new Vector3(-26, 0, 4), new Vector3(26, 0, 6), new Vector3(-6, 0, -24), new Vector3(10, 0, -25), new Vector3(27, 0, -10), new Vector3(-27, 0, -10) })
            {
                Vector3 lean = Quaternion.Euler(0, Maps.Range(r, 0, 360), 0) * Vector3.forward, p = at;
                float height = Maps.Range(r, 5.5f, 8);
                for (int i = 1; i <= 7; i++)
                {
                    Vector3 next = at + Vector3.up * height * i / 7f + lean * (i * i / 49f) * 2.2f;
                    World.Beam(root, p, next, 0.34f - i * 0.02f, i % 2 == 0 ? trunk : wet);
                    p = next;
                }
                for (int i = 0; i < 7; i++)
                {
                    Vector3 d = Quaternion.Euler(0, i * 51.4f, 0) * Vector3.forward;
                    Vector3 mid = p + d * 1.7f + Vector3.up * 0.35f, tip = p + d * 3.2f + Vector3.down * 0.7f;
                    World.Beam(root, p, mid, 0.12f, leaf);
                    World.Shape(PrimitiveType.Sphere, root, (p + mid) * 0.5f, new Vector3(0.8f, 0.16f, 2), leaf, true, Quaternion.LookRotation(mid - p));
                    World.Shape(PrimitiveType.Sphere, root, (mid + tip) * 0.5f, new Vector3(0.65f, 0.12f, 2), leaf, true, Quaternion.LookRotation(tip - mid));
                }
                for (int i = 0; i < 3; i++)
                    World.Ball(root, p + Quaternion.Euler(0, i * 120, 0) * new Vector3(0, -0.35f, 0.3f), Vector3.one * 0.42f, World.Hex(0x6b4528));
            }

            // Lifeguard tower.
            var tower = new Vector3(14, 0, 3);
            for (int s = -1; s <= 1; s += 2)
                for (int t = -1; t <= 1; t += 2)
                    World.Beam(root, tower + new Vector3(s * 2, 0, t * 2), tower + new Vector3(s * 1.4f, 3.4f, t * 1.4f), 0.16f, white);
            World.Box(root, tower + Vector3.up * 3.5f, new Vector3(3.8f, 0.25f, 3.8f), plank);
            World.Box(root, tower + new Vector3(0, 4.5f, -1.3f), new Vector3(2.6f, 1.8f, 0.2f), red);
            for (int s = -1; s <= 1; s += 2)
                World.Beam(root, tower + new Vector3(s * 1.6f, 3.6f, 1.6f), tower + new Vector3(s * 1.6f, 5.8f, 1.6f), 0.08f, white);
            World.Box(root, tower + Vector3.up * 5.95f, new Vector3(4.2f, 0.25f, 4.2f), red);
            for (int i = 0; i < 4; i++)
                World.Beam(root, tower + new Vector3(-2.1f, 0.7f + i * 0.75f, -0.8f), tower + new Vector3(-2.1f, 0.7f + i * 0.75f, 0.8f), 0.09f, plank);

            // Long wooden pier.
            for (float z = 7.5f; z <= 28; z += 0.9f)
                World.Box(root, new Vector3(-15, 1.6f, z), new Vector3(3.2f, 0.2f, 0.8f), plank);
            for (float z = 8; z <= 28; z += 4)
                for (int s = -1; s <= 1; s += 2)
                {
                    World.Beam(root, new Vector3(-15 + s * 1.7f, 0, z), new Vector3(-15 + s * 1.7f, 2.7f, z), 0.18f, trunk);
                    World.Ball(root, new Vector3(-15 + s * 1.7f, 2.8f, z), Vector3.one * 0.3f, World.Hex(0xffd766), false, 0.9f);
                }
            World.Box(root, new Vector3(-15, 0.6f, 6.4f), new Vector3(3.2f, 0.4f, 1.2f), plank);   // step up

            // Bouncy umbrellas.
            Color[] shade = { red, World.Hex(0xffd93b), World.Hex(0x7b4bc4), World.Hex(0xff8a3d) };
            var spots = new[] { new Vector3(-5, 0, 4), new Vector3(5, 0, 2), new Vector3(-21, 0, -1), new Vector3(21, 0, -18) };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = spots[i];
                World.Beam(root, p, p + Vector3.up * 2, 0.08f, white);
                World.Ball(root, p + Vector3.up * 2.05f, new Vector3(2.8f, 0.55f, 2.8f), shade[i]).AddComponent<Surface>().bounce = 7f;
                World.Box(root, p + new Vector3(1.4f, 0.06f, -0.8f), new Vector3(1, 0.1f, 2), shade[(i + 1) % 4], true, 20);
            }

            // Sandcastle.
            var castle = new Vector3(0, 0, -17);
            World.Box(root, castle + Vector3.up * 1, new Vector3(6, 2, 6), wet);
            World.Box(root, castle + Vector3.up * 2.5f, new Vector3(3.4f, 1, 3.4f), sand);
            for (int s = -1; s <= 1; s += 2)
                for (int t = -1; t <= 1; t += 2)
                {
                    var c = castle + new Vector3(s * 3, 0, t * 3);
                    World.Beam(root, c, c + Vector3.up * 3, 0.8f, wet);
                    Scenery.Cone(root, c + Vector3.up * 3, 0.9f, 1.2f, red, 4);
                }
            World.Box(root, castle + new Vector3(0, 0.7f, 3.05f), new Vector3(1.2f, 1.4f, 0.05f), trunk, false);

            // Rock cave.
            var cave = new Vector3(-21, 0, -22);
            for (int i = 0; i < 11; i++)
            {
                float a = (35 + i * 29) * Mathf.Deg2Rad;
                World.Ball(root, cave + new Vector3(Mathf.Sin(a) * 4.6f, 1.1f, Mathf.Cos(a) * 4.6f), new Vector3(3, 3.4f, 3), rock);
            }
            World.Ball(root, cave + Vector3.up * 3.8f, new Vector3(9.5f, 2.2f, 9.5f), rock);
            for (int i = 0; i < 6; i++)
                World.Ball(root, cave + new Vector3(Maps.Range(r, -2, 2), 0.2f, Maps.Range(r, -2, 2)), Vector3.one * 0.25f, World.Hex(0xc9f6ff), false, 1f);

            // Shipwreck with a mast and a crow's nest.
            var ship = new Vector3(19, 0, 22);
            var tilt = Quaternion.Euler(0, 25, 8);
            World.Shape(PrimitiveType.Cube, root, ship + Vector3.up * 0.9f, new Vector3(4.6f, 0.3f, 9), plank, true, tilt);
            for (int s = -1; s <= 1; s += 2)
                World.Shape(PrimitiveType.Cube, root, ship + tilt * new Vector3(s * 2.3f, 1.7f, 0), new Vector3(0.3f, 1.4f, 9), trunk, true, tilt);
            World.Shape(PrimitiveType.Cube, root, ship + tilt * new Vector3(0, 1.7f, -4.5f), new Vector3(4.6f, 1.4f, 0.3f), trunk, true, tilt);
            World.Beam(root, ship + Vector3.up, ship + Vector3.up * 8.5f, 0.28f, trunk);
            World.Beam(root, ship + new Vector3(-2.4f, 6, 0), ship + new Vector3(2.4f, 6, 0), 0.14f, trunk);
            World.Box(root, ship + new Vector3(0, 4.6f, 0.1f), new Vector3(3.8f, 2.4f, 0.08f), white);
            World.Beam(root, ship + Vector3.up * 8.5f, ship + Vector3.up * 8.7f, 1, plank);

            for (int i = 0; i < 50; i++)   // shells and starfish
                World.Ball(root, new Vector3(Maps.Range(r, -29, 29), 0.06f, Maps.Range(r, -29, 8)), new Vector3(0.24f, 0.09f, 0.24f),
                    i % 3 == 0 ? World.Hex(0xff8a6b) : white, false);

            Maps.Course(root, info, plank, trunk, 0,
                new Vector3(2, 0.6f, 12), new Vector3(3.5f, 1.2f, 14.5f), new Vector3(2.5f, 1.9f, 17), new Vector3(4.5f, 2.6f, 19.5f),
                new Vector3(7, 3.3f, 21), new Vector3(8, 4, 24), new Vector3(11, 4.6f, 25), new Vector3(12, 5.2f, 28));

            info.secrets.Add(cave + Vector3.up * 0.7f);
            info.secrets.Add(new Vector3(-15, 2.3f, 27.5f));
            info.secrets.Add(ship + Vector3.up * 9.5f);
            Maps.Coins(info, r, 14, 24, 0.7f);
        }
    }
}
