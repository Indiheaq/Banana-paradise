using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    public class MapInfo
    {
        public Vector3 spawn = new Vector3(0, 1.2f, 0);
        public float killY = -10f, gravity = 9.81f, fogDensity = 0.008f;
        public Color sky = World.Hex(0x9fd4ff), ambient = World.Hex(0x8c97a8), sun = World.Hex(0xfff1d6);
        public Vector3 sunAngles = new Vector3(48, -35, 0);
        public readonly List<Vector3> course = new List<Vector3>();     // parkour checkpoints, last one is the finish
        public readonly List<Vector3> secrets = new List<Vector3>();
        public readonly List<Vector3> coins = new List<Vector3>();
    }

    public static class Maps
    {
        public static readonly string[] Names = { "Forest", "City", "Mountain", "Lava", "Zero Gravity", "Meet Owner", "Beach" };
        public const int Paradise = 5;

        public static MapInfo Build(int map, Transform root)
        {
            var info = new MapInfo();
            var rng = new System.Random(1000 + map);   // same layout on every device
            switch (map)
            {
                case 1: CityMap.Build(root, info, rng); break;
                case 2: MountainMap.Build(root, info, rng); break;
                case 3: LavaMap.Build(root, info, rng); break;
                case 4: SpaceMap.Build(root, info, rng); break;
                case Paradise: ParadiseMap.Build(root, info, rng); break;
                case 6: BeachMap.Build(root, info, rng); break;
                default: ForestMap.Build(root, info, rng); break;
            }
            return info;
        }

        public static float Range(System.Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }

        /// <summary>Stepping posts for a parkour course; records each top as a checkpoint.</summary>
        public static void Course(Transform root, MapInfo info, Color top, Color post, float baseY, params Vector3[] points)
        {
            foreach (var p in points)
            {
                World.Box(root, p + Vector3.down * 0.15f, new Vector3(1.1f, 0.3f, 1.1f), top);
                if (p.y - 0.3f > baseY)
                    World.Beam(root, new Vector3(p.x, baseY, p.z), new Vector3(p.x, p.y - 0.3f, p.z), 0.18f, post);
                info.course.Add(p + Vector3.up * 0.7f);
            }
        }

        public static void Walls(Transform root, float half, float height, Color color)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                World.Box(root, new Vector3(s * half, height / 2, 0), new Vector3(1.5f, height, half * 2), color);
                World.Box(root, new Vector3(0, height / 2, s * half), new Vector3(half * 2, height, 1.5f), color);
            }
        }

        public static void Coins(MapInfo info, System.Random r, int count, float half, float y)
        {
            for (int i = 0; i < count; i++) info.coins.Add(new Vector3(Range(r, -half, half), y, Range(r, -half, half)));
        }
    }
}
