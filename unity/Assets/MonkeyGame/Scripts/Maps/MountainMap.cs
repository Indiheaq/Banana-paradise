using UnityEngine;

namespace Branchbound
{
    public static class MountainMap
    {
        public static void Build(Transform root, MapInfo info, System.Random r)
        {
            Color snow = World.Hex(0xeef4ff), stone = World.Hex(0x66708a), ice = World.Hex(0x9fe0f5), pine = World.Hex(0x2c6e5a);
            info.sky = World.Hex(0xc4dcf2);
            info.fogDensity = 0.015f;

            World.Box(root, new Vector3(0, -0.5f, 0), new Vector3(64, 1, 64), snow);
            Maps.Walls(root, 32, 14, stone);

            // Terraced peak north of spawn, with ledges to climb.
            var peak = new Vector3(0, 0, 18);
            for (int i = 0; i < 6; i++)
            {
                float size = 18 - i * 2.8f, y = i * 1.8f;
                World.Box(root, peak + new Vector3(0, y + 0.8f, 0), new Vector3(size, 1.6f, size), stone);
                World.Box(root, peak + new Vector3(0, y + 1.7f, 0), new Vector3(size + 0.2f, 0.2f, size + 0.2f), snow);
                for (int k = 0; k < 3; k++)
                    World.Box(root, peak + new Vector3(Maps.Range(r, -size / 2, size / 2), y + 0.9f, -size / 2 - 0.2f),
                        new Vector3(0.7f, 0.2f, 0.5f), stone);
            }
            World.Beam(root, peak + Vector3.up * 10.8f, peak + Vector3.up * 13f, 0.07f, World.Hex(0x333333));
            World.Box(root, peak + new Vector3(0.5f, 12.6f, 0), new Vector3(0.9f, 0.6f, 0.05f), World.Hex(0xe5484d), false);

            // Frozen pond (slippery).
            World.Box(root, new Vector3(-14, 0.05f, -4), new Vector3(12, 0.1f, 12), ice).AddComponent<Surface>().slip = 0.95f;

            // Ice tunnel cave.
            var cave = new Vector3(20, 0, -6);
            World.Box(root, cave + new Vector3(-2, 1.4f, 0), new Vector3(0.8f, 2.8f, 14), stone);
            World.Box(root, cave + new Vector3(2, 1.4f, -3), new Vector3(0.8f, 2.8f, 8), stone);
            World.Box(root, cave + new Vector3(2, 1.4f, 5.5f), new Vector3(0.8f, 2.8f, 3), stone);
            World.Box(root, cave + new Vector3(0, 3.2f, 0), new Vector3(5, 0.8f, 14), stone);
            World.Box(root, cave + new Vector3(5, 1.4f, 2.5f), new Vector3(0.8f, 2.8f, 4), stone);       // side chamber
            World.Box(root, cave + new Vector3(3.5f, 3.2f, 2.5f), new Vector3(3, 0.8f, 4), stone);
            World.Box(root, cave + new Vector3(3.5f, 1.4f, 4.5f), new Vector3(3, 2.8f, 0.5f), ice);
            for (int i = 0; i < 7; i++)
                World.Ball(root, cave + new Vector3(Maps.Range(r, -1.4f, 1.4f), 2.6f, -6 + i * 2), new Vector3(0.15f, 0.5f, 0.15f), ice, false, 0.7f);

            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(Maps.Range(r, -29, 29), 0, Maps.Range(r, -29, 4));
                if (p.magnitude < 8 || p.x > 12 || (p.x < -6 && p.z > -12)) continue;
                World.Beam(root, p, p + Vector3.up * 4, 0.3f, World.Hex(0x5a3d2b));
                for (int c = 0; c < 4; c++)
                    World.Beam(root, p + Vector3.up * (1.6f + c * 0.9f), p + Vector3.up * (1.95f + c * 0.9f), 1.4f - c * 0.3f, c % 2 == 0 ? pine : snow);
            }

            Maps.Course(root, info, ice, stone, 0,
                new Vector3(-17, 0.6f, 13), new Vector3(-19, 1.3f, 15), new Vector3(-22, 2f, 15), new Vector3(-23, 2.7f, 18),
                new Vector3(-21, 3.4f, 20.5f), new Vector3(-18, 4.1f, 21), new Vector3(-17, 4.9f, 24), new Vector3(-20, 5.7f, 26));

            info.secrets.Add(cave + new Vector3(3.8f, 0.6f, 2.5f));
            info.secrets.Add(peak + new Vector3(-0.8f, 11.6f, 0.8f));
            info.secrets.Add(peak + new Vector3(0, 0.6f, 11));       // behind the peak
            Maps.Coins(info, r, 14, 26, 0.7f);
        }
    }
}
