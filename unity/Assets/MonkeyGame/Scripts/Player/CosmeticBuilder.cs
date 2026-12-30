using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace Branchbound
{
    /// <summary>Builds the shop cosmetics from the lines in CosmeticData (made by tools/make_cosmetics.py).</summary>
    public static class CosmeticBuilder
    {
        public class Item
        {
            public int category, index, price;
            public string name;
            public readonly List<string[]> lines = new List<string[]>();
        }

        static List<Item> items;

        public static List<Item> Items
        {
            get
            {
                if (items != null) return items;
                items = new List<Item>();
                Item current = null;
                foreach (var raw in CosmeticData.Text.Split('\n'))
                {
                    var t = raw.Trim().Split(' ');
                    if (t[0] == "i")
                    {
                        current = new Item { category = int.Parse(t[1]), index = int.Parse(t[2]), price = int.Parse(t[3]),
                            name = string.Join(" ", t, 4, t.Length - 4) };
                        items.Add(current);
                    }
                    else if (current != null && t[0].Length > 0) current.lines.Add(t);
                }
                return items;
            }
        }

        static readonly Dictionary<string, Material> seeThrough = new Dictionary<string, Material>();

        static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
        static Vector3 V(string[] t, int at) { return new Vector3(N(t[at]), N(t[at + 1]), N(t[at + 2])); }

        /// <param name="head">Where parts anchored to the head go (the head, or its hat or glasses group).</param>
        public static void Wear(int category, int index, Transform head, Transform torso, Transform[] hands, Color fur, Color skin, bool local)
        {
            if (index <= 0) return;
            var item = Items.Find(i => i.category == category && i.index == index);
            if (item == null) return;
            Transform group = null;
            var outer = new Stack<Transform>();   // groups can sit inside groups
            var made = new List<Renderer>();
            foreach (var t in item.lines)
            {
                if (t[0] == "g")
                {
                    var parent = group != null ? group : t[2] == "head" ? head : t[2] == "handL" ? hands[0] : torso;
                    outer.Push(group);
                    group = new GameObject("Moving").transform;
                    group.SetParent(parent, false);
                    group.localPosition = V(t, 3);
                    if (t[1] == "flap") group.gameObject.AddComponent<Flap>().side = N(t[6]);
                    else if (t[1] == "spin") group.gameObject.AddComponent<Orbit>();
                    else if (t[1] == "bob") group.gameObject.AddComponent<Bob>();
                    else if (t[1] == "wind") group.gameObject.AddComponent<Wind>().tilt = N(t[6]);
                    else if (t[1] == "gummy") group.gameObject.AddComponent<GummyBear>().head = head;
                    else if (t[1] == "flicker") group.gameObject.AddComponent<Flicker>();
                    else
                    {
                        var cute = group.gameObject.AddComponent<CapyMotion>();
                        cute.move = t[1];
                        cute.side = N(t[6]);
                    }
                }
                else if (t[0] == "e") group = outer.Pop();
                else if (t[0] == "r") Recolour(t[1], torso.parent, fur, skin);
                else if (t[0] == "l") Lightning.Around(torso, Vector3.zero, World.Hex(0x7fd4ff));
                else if (t[0] == "p")
                {
                    Vector3 at = V(t, 3), size = V(t, 6), turn = V(t, 11);
                    if (group != null) made.Add(Part(t, group, at, size, turn));
                    else if (t[2] == "hands" || t[2] == "handR")
                    {
                        // Hand parts are designed for the right hand and mirrored for the left.
                        for (int side = t[2] == "hands" ? 0 : 1; side < 2; side++)
                        {
                            float mirror = side == 0 ? -1 : 1;
                            made.Add(Part(t, hands[side], new Vector3(at.x * mirror, at.y, at.z), size,
                                new Vector3(turn.x, turn.y * mirror, turn.z * mirror)));
                        }
                    }
                    else made.Add(Part(t, t[2] == "head" ? head : torso, at, size, turn));
                }
            }
            // Your own aura must not sit in front of your eyes.
            if (local && category == Cosmetics.Aura)
                foreach (var r in made)
                    if (torso.InverseTransformPoint(r.transform.position).y > 0.15f) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        static Renderer Part(string[] t, Transform parent, Vector3 at, Vector3 size, Vector3 turn)
        {
            Transform part;
            if (t[1] == "S" || t[1] == "C" || t[1] == "Y")
            {
                var type = t[1] == "S" ? PrimitiveType.Sphere : t[1] == "C" ? PrimitiveType.Cube : PrimitiveType.Cylinder;
                part = World.Shape(type, parent, at, size, Color.white, false).transform;
            }
            else
            {
                var go = new GameObject("Shape");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = Shape(t[1]);
                go.AddComponent<MeshRenderer>();
                part = go.transform;
                part.localPosition = at;
                part.localScale = size;
            }
            part.localRotation = Quaternion.Euler(turn);
            var r = part.GetComponent<MeshRenderer>();
            Color color;
            ColorUtility.TryParseHtmlString("#" + t[9], out color);
            string kind = t[10];
            if (kind == "g") r.sharedMaterial = World.Gold(color);
            else if (kind == "d") r.sharedMaterial = World.Shine(color, new Color(0.35f, 0.55f, 0.85f), Color.white);
            else if (kind == "e") r.sharedMaterial = World.Mat(color, 0.9f);
            else if (kind == "a" || kind == "t")
            {
                r.sharedMaterial = SeeThrough(kind == "a" ? "BranchboundAura" : "BranchboundGlass", color, kind == "a" ? 0.6f : 0.45f);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            else r.sharedMaterial = World.Mat(color);
            return r;
        }

        static Material SeeThrough(string shader, Color color, float alpha)
        {
            string key = shader + ColorUtility.ToHtmlStringRGB(color);
            Material m;
            if (seeThrough.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Resources.Load<Shader>(shader));
            color.a = alpha;
            m.color = color;
            seeThrough[key] = m;
            return m;
        }

        /// <summary>Cone, dome and ring, sized like Unity's own cylinder and sphere.</summary>
        static Mesh Shape(string kind)
        {
            if (kind == "K")
                return MonkeyAvatar.Lathe("cone", new Vector2(-1f, 0f), new Vector2(-1f, 0.5f), new Vector2(-1f, 0.5f), new Vector2(1f, 0.001f));
            var profile = new Vector2[9];
            if (kind == "D")
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * Mathf.PI / 16f;
                    profile[i] = new Vector2(0.5f * Mathf.Sin(a), 0.5f * Mathf.Cos(a));
                }
                return MonkeyAvatar.Lathe("dome", profile);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI / 4f;
                profile[i] = new Vector2(0.05f * Mathf.Sin(a), 0.5f + 0.05f * Mathf.Cos(a));
            }
            return MonkeyAvatar.Lathe("ring", profile);
        }

        static void Recolour(string kind, Transform monkey, Color fur, Color skin)
        {
            foreach (var r in monkey.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.GetComponent<TextMesh>() != null) continue;
                var now = r.sharedMaterial.color;
                bool isFur = now == fur;
                if (!isFur && now != skin) continue;
                if (kind == "suit")
                {
                    // Jacket and sleeves only: the chest, the belly patch and the arms.
                    var part = r.transform;
                    bool jacket = part.name == "Chest" || (!isFur && part.parent.name == "Torso");
                    bool sleeve = isFur && part.parent == monkey && part.name != "Neck";
                    if (jacket || sleeve) r.sharedMaterial = World.Mat(World.Hex(0x1f2a44));
                    continue;
                }
                if (kind == "gold") r.sharedMaterial = World.Gold(World.Hex(isFur ? 0xffb400 : 0xffd447));
                else if (kind == "diamond")
                    r.sharedMaterial = World.Shine(World.Hex(isFur ? 0xbfefff : 0xe6fbff), new Color(0.35f, 0.55f, 0.85f), Color.white);
                else r.sharedMaterial = SeeThrough("BranchboundGlass", World.Hex(isFur ? 0x8fb8ff : 0xd0e2ff), 0.45f);
            }
        }
    }
}
