using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>A peeled banana with yellow, blue and black paint brushes stuck through it. Built from code.</summary>
    public static class BananaBrushes
    {
        class Part
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
        }

        const float S = 1f / 1600f;   // drawing units to metres
        static readonly Dictionary<int, Mesh> withBrushes = new Dictionary<int, Mesh>(), plain = new Dictionary<int, Mesh>();
        static Dictionary<int, Part> parts;

        public static Transform Create(Transform parent, bool brushes = true, bool golden = false)
        {
            var cache = brushes ? withBrushes : plain;
            var root = new GameObject("BananaBrushes").transform;
            root.SetParent(parent, false);
            if (cache.Count == 0 || cache[0xffd93b] == null) Build(cache, brushes);
            foreach (var pair in cache)
            {
                var go = new GameObject("BananaPart");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = pair.Value;
                int shade = golden ? Gold(pair.Key) : pair.Key;   // paint keeps its own colour
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    shade == pair.Key ? World.Mat(World.Hex(shade)) : World.Gold(World.Hex(shade));
            }
            return root;
        }

        // Paint colours stay as they are; everything else turns to shades of gold.
        static int Gold(int color)
        {
            switch (color)
            {
                case 0xffd93b: return 0xffbf1f;   // peel
                case 0xfff0b8:
                case 0xfff6d6: return 0xfff1a8;   // fruit
                case 0x6b4a1f: return 0xb8860b;   // stem
                case 0x8a5228: return 0xd99a14;   // brush handles
                case 0xc9ced6: return 0xffe680;   // brush collars
                case 0x3a2806: return 0x8a6508;   // holes
                default: return color;
            }
        }

        static Vector3 P(float x, float y, float z = 0f) { return new Vector3((x - 428f) * S, (700f - y) * S, z * S); }

        static void Add(int color, List<Vector3> v, List<int> t)
        {
            Part part;
            if (!parts.TryGetValue(color, out part)) parts[color] = part = new Part();
            int offset = part.vertices.Count;
            part.vertices.AddRange(v);
            foreach (int i in t) part.triangles.Add(i + offset);
        }

        static void Flip(List<int> t)
        {
            for (int i = 0; i < t.Count; i += 3) { int keep = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = keep; }
        }

        /// <summary>Rings of the given radii along a path, with closed ends.</summary>
        static void Tube(int color, Vector3[] path, float[] radii, int sides)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            int rings = path.Length;
            Vector3 u = Vector3.zero;
            for (int i = 0; i < rings; i++)
            {
                Vector3 d = (path[Mathf.Min(i + 1, rings - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) u = Vector3.Cross(d, Mathf.Abs(d.z) < 0.9f ? Vector3.forward : Vector3.right);
                u = (u - d * Vector3.Dot(u, d)).normalized;
                Vector3 side = Vector3.Cross(d, u);
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides;
                    v.Add(path[i] + (u * Mathf.Cos(a) + side * Mathf.Sin(a)) * radii[i] * S);
                }
            }
            for (int i = 0; i < rings - 1; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * sides + j, b = i * sides + (j + 1) % sides;
                t.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
            }
            for (int end = 0; end < 2; end++)
            {
                int ring = end == 0 ? 0 : rings - 1, centre = v.Count;
                v.Add(path[ring]);
                for (int j = 0; j < sides; j++)
                {
                    int a = ring * sides + j, b = ring * sides + (j + 1) % sides;
                    t.AddRange(end == 0 ? new[] { centre, a, b } : new[] { centre, b, a });
                }
            }
            // Turn the surface outwards if it came out inside out.
            float volume = 0f;
            for (int i = 0; i < t.Count; i += 3)
                volume += Vector3.Dot(v[t[i]] - path[0], Vector3.Cross(v[t[i + 1]] - path[0], v[t[i + 2]] - path[0]));
            if (volume < 0f) Flip(t);
            Add(color, v, t);
        }

        static float Sample(float[] keys, float f)
        {
            float x = Mathf.Clamp01(f) * (keys.Length - 1);
            int i = Mathf.Min((int)x, keys.Length - 2);
            return Mathf.Lerp(keys[i], keys[i + 1], x - i);
        }

        static void Profile(int color, float x, float[] heights, float[] radii, int steps, int sides)
        {
            var path = new Vector3[steps];
            var r = new float[steps];
            for (int i = 0; i < steps; i++)
            {
                path[i] = P(x, Sample(heights, i / (steps - 1f)));
                r[i] = Sample(radii, i / (steps - 1f));
            }
            Tube(color, path, r, sides);
        }

        /// <summary>One strip of open peel: yellow outside, cream inside.</summary>
        static void Flap(float angle, float length)
        {
            const int Rows = 12, Cols = 7;
            float a = angle * Mathf.Deg2Rad;
            Vector3 outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), across = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            for (int layer = 0; layer < 2; layer++)
            {
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int i = 0; i < Rows; i++)
                {
                    float f = i / (Rows - 1f);
                    float y = 335f + (Sample(new[] { 335f, 285f, 278f, 315f, 375f }, f) - 335f) * length;
                    float r = 101f + (Sample(new[] { 101f, 135f, 185f, 225f, 245f }, f) - 101f) * length;
                    float width = Sample(new[] { 66f, 60f, 52f, 36f, 2f }, f);
                    for (int j = 0; j < Cols; j++)
                    {
                        float w = j / (Cols - 1f) * 2f - 1f;
                        v.Add(P(428, y) + outward * ((r + (layer == 0 ? 3f : -3f) - 12f * w * w) * S) + across * (w * width * S));
                    }
                }
                for (int i = 0; i < Rows - 1; i++)
                for (int j = 0; j < Cols - 1; j++)
                {
                    int p = i * Cols + j;
                    t.AddRange(new[] { p, p + Cols, p + 1, p + 1, p + Cols, p + Cols + 1 });
                }
                // Check the middle of the strip: the outer layer faces away from the fruit, the inner one towards it.
                int k = t.Count / 2 / 6 * 6;
                Vector3 normal = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
                Vector3 wanted = (outward + Vector3.up).normalized * (layer == 0 ? 1f : -1f);
                if (Vector3.Dot(normal, wanted) < 0f) Flip(t);
                Add(layer == 0 ? 0xffd93b : 0xfff0b8, v, t);
            }
        }

        static float BodyRadius(float y)
        {
            float[] ys = { 122, 310, 400, 500, 600, 660, 700, 735 }, rs = { 60, 104, 110, 101, 74, 48, 24, 20 };
            for (int i = 1; i < ys.Length; i++)
                if (y <= ys[i]) return Mathf.Lerp(rs[i - 1], rs[i], Mathf.InverseLerp(ys[i - 1], ys[i], y));
            return rs[rs.Length - 1];
        }

        static void Brush(Vector3 tip, Vector3 tail, int paint)
        {
            Vector3 d = (tip - tail).normalized;
            Tube(0x8a5228, new[] { tail, tail + d * 4 * S, tip - d * 55 * S }, new[] { 9f, 13f, 13f }, 10);
            Tube(0xc9ced6, new[] { tip - d * 62 * S, tip - d * 36 * S }, new[] { 18f, 18f }, 12);
            float[] along = { -38, -20, 0, 18, 36, 52 }, radii = { 15, 30, 31, 23, 11, 1 };
            var path = new Vector3[along.Length];
            for (int i = 0; i < along.Length; i++) path[i] = tip + d * along[i] * S;
            Tube(paint, path, radii, 14);

            // A dark ring at each place the handle goes into the banana.
            Vector3 first = Vector3.zero, last = Vector3.zero;
            bool found = false;
            for (int i = 0; i <= 400; i++)
            {
                Vector3 q = Vector3.Lerp(tail, tip, i / 400f);
                if (new Vector2(q.x, q.z).magnitude > BodyRadius(700f - q.y / S) * S) continue;
                if (!found) { first = q; found = true; }
                last = q;
            }
            if (!found) return;
            foreach (var q in new[] { first, last })
                Tube(0x3a2806, new[] { q - d * 7 * S, q + d * 7 * S }, new[] { 20f, 20f }, 14);
        }

        static void Splotch(float x, float y, int color)
        {
            float[] dx = { 0, 20, -19, 8, -14 }, dy = { 0, -12, -9, 21, 17 }, r = { 26, 15, 14, 13, 11 };
            for (int i = 0; i < r.Length; i++)
            {
                float px = x + dx[i], py = y + dy[i], body = BodyRadius(py);
                float z = Mathf.Sqrt(Mathf.Max(body * body - (px - 428) * (px - 428), 0f));
                Vector3 centre = P(px, py, z - 1), normal = new Vector3(px - 428, 0, z).normalized;
                Tube(color, new[] { centre - normal * 5 * S, centre + normal * 3 * S, centre + normal * 5 * S },
                    new[] { r[i], r[i] * 0.9f, r[i] * 0.5f }, 10);
            }
        }

        static void Build(Dictionary<int, Mesh> cache, bool brushes)
        {
            parts = new Dictionary<int, Part>();
            cache.Clear();
            Profile(0xffd93b, 428, new[] { 700f, 660, 600, 500, 400, 310 }, new[] { 24f, 48, 74, 101, 110, 104 }, 16, 24);
            Profile(0xfff6d6, 426, new[] { 330f, 250, 190, 150, 130, 122 }, new[] { 88f, 82, 70, 52, 30, 4 }, 14, 18);
            Tube(0x6b4a1f, new[] { P(440, 735), P(432, 710), P(428, 695) }, new[] { 24f, 21, 26 }, 10);
            Flap(0, 1f); Flap(180, 1f); Flap(90, 0.8f); Flap(270, 0.85f);
            if (brushes)
            {
                Brush(P(165, 228, 34), P(630, 665, 34), 0xfff200);
                Brush(P(665, 215, -34), P(215, 665, -34), 0x1e6bff);
                Brush(P(125, 485), P(700, 440), 0x18181a);
                Splotch(412, 405, 0x1e6bff);
                Splotch(408, 520, 0xfff200);
                Splotch(447, 612, 0x18181a);
            }
            foreach (var pair in parts)
            {
                var mesh = new Mesh { name = "Banana_" + pair.Key.ToString("x6") };
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetTriangles(pair.Value.triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                cache[pair.Key] = mesh;
            }
        }
    }
}
