using UnityEngine;

namespace Branchbound
{
    /// <summary>Building blocks shared by the maps.</summary>
    public static class Scenery
    {
        /// <summary>A sagging plank bridge with rope rails you can grab.</summary>
        public static void Bridge(Transform root, Vector3 a, Vector3 b, Color wood, Color rope)
        {
            Vector3 flat = new Vector3(b.x - a.x, 0, b.z - a.z);
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            Vector3 side = Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.85f;
            int planks = Mathf.Max(3, Mathf.CeilToInt(flat.magnitude / 0.6f));
            Vector3 last = a;
            for (int i = 0; i <= planks; i++)
            {
                float t = i / (float)planks;
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.7f;
                World.Box(root, p, new Vector3(1.6f, 0.14f, 0.5f), wood, true, yaw);
                if (i > 0)
                    for (int s = -1; s <= 1; s += 2)
                        World.Beam(root, last + side * s + Vector3.up * 0.9f, p + side * s + Vector3.up * 0.9f, 0.05f, rope);
                if (i % 4 == 0 || i == planks)
                    for (int s = -1; s <= 1; s += 2)
                        World.Beam(root, p + side * s, p + side * s + Vector3.up * 0.9f, 0.05f, rope);
                last = p;
            }
        }

        /// <summary>A cone made of stacked discs: pine branches, volcano and mountain tops.</summary>
        public static void Cone(Transform root, Vector3 foot, float radius, float height, Color color, int layers, bool solid = true)
        {
            for (int i = 0; i < layers; i++)
            {
                float step = height / layers;
                World.Beam(root, foot + Vector3.up * step * i, foot + Vector3.up * step * (i + 1), radius * (1f - i / (float)layers), color, solid);
            }
        }
    }
}
