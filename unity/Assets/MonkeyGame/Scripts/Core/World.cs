using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Builds all geometry, materials and world text from code.</summary>
    public static class World
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        public static Material Mat(Color color, float glow = 0f)
        {
            string key = ColorUtility.ToHtmlStringRGB(color) + glow.ToString("0.0");
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Resources.Load<Shader>("Branchbound"));
            m.name = "BB_" + key;
            m.color = color;
            m.SetFloat("_Glow", glow);
            m.enableInstancing = true;
            materials[key] = m;
            return m;
        }

        /// <summary>Shiny gold material, shared between everything with the same colour.</summary>
        public static Material Gold(Color color)
        {
            string key = "gold" + ColorUtility.ToHtmlStringRGB(color);
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Resources.Load<Shader>("BranchboundGold"));
            m.name = "BB_" + key;
            m.color = color;
            m.enableInstancing = true;
            materials[key] = m;
            return m;
        }

        /// <summary>A polished material with its own shadow and sky colours.</summary>
        public static Material Shine(Color color, Color shade, Color sky)
        {
            string key = "shine" + ColorUtility.ToHtmlStringRGB(color);
            Material m;
            if (materials.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Gold(color));
            m.name = "BB_" + key;
            m.SetColor("_Shade", shade);
            m.SetColor("_Sky", sky);
            materials[key] = m;
            return m;
        }

        public static GameObject Shape(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
            Color color, bool solid = true, Quaternion? rotation = null, float glow = 0f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color, glow);

            var collider = go.GetComponent<Collider>();
            bool uniform = Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.y, scale.z);
            bool needsHull = type == PrimitiveType.Cylinder || (type == PrimitiveType.Sphere && !uniform);
            if (!solid) Object.DestroyImmediate(collider);
            else if (needsHull)
            {
                Object.DestroyImmediate(collider);
                var hull = go.AddComponent<MeshCollider>();
                hull.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                hull.convex = true;
            }
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 position, Vector3 size, Color color,
            bool solid = true, float yaw = 0f, float glow = 0f)
        {
            return Shape(PrimitiveType.Cube, parent, position, size, color, solid, Quaternion.Euler(0, yaw, 0), glow);
        }

        public static GameObject Ball(Transform parent, Vector3 position, Vector3 size, Color color,
            bool solid = true, float glow = 0f)
        {
            return Shape(PrimitiveType.Sphere, parent, position, size, color, solid, null, glow);
        }

        /// <summary>A cylinder stretched between two points (trunks, branches, vines, pipes).</summary>
        public static GameObject Beam(Transform parent, Vector3 from, Vector3 to, float radius, Color color, bool solid = true)
        {
            Vector3 d = to - from;
            return Shape(PrimitiveType.Cylinder, parent, (from + to) * 0.5f,
                new Vector3(radius * 2, d.magnitude * 0.5f, radius * 2), color, solid,
                Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        public static TextMesh Label(Transform parent, Vector3 localPosition, string text, float height, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var t = go.AddComponent<TextMesh>();
            t.font = Font;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            t.fontSize = 64;
            t.characterSize = height * 10f / 64f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = color;
            t.text = text;
            return t;
        }
    }
}
