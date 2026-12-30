using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Branchbound
{
    public static class Cosmetics
    {
        public static readonly string[] FurNames = { "Cocoa", "Honey", "Ink", "Cloud", "Berry", "Sky", "Moss", "Tangerine", "Grape", "Rose", "Solid Gold" };
        public const int GoldFur = 10;
        public const int Hat = 0, Face = 1, Extra = 2, Back = 3, Aura = 4, Hands = 5, Suit = 6, Pet = 7;
        public const int Gift = 8;   // handed out by the owner, never sold
        public const int WindSword = 1, ApeBeanie = 2, ShoulderCat = 4, GummyBear = 8;   // bits
        public static readonly string[] GiftNames = { "Wind Sword", "Ape Beanie", "Shoulder Cat", "Gummy Bear" };
        static readonly int[] fur = { 0x7a4a2a, 0xd9a441, 0x2b2b33, 0xe9e6df, 0xb83250, 0x3d9be9, 0x5b8c3a, 0xf0762b, 0x7b4bc4, 0xf28ab2, 0xffb400 };
        public static Color Fur(int i) { return World.Hex(fur[Mathf.Abs(i) % fur.Length]); }

        public static readonly string[] Categories = { "Hat", "Glasses", "Extra", "Back", "Aura", "Hands", "Suit", "Pet" };
        public static readonly string[][] Names;
        public static readonly int[][] Prices;

        static readonly string[][] OldNames =
        {
            new[] { "None", "Cap", "Top Hat", "Golden Crown", "Party Hat", "Leaf", "Demon Horns", "Video Star Cap", "Music Note Cap", "Gold Headphones", "Owner Crown", "Golden Banana Hat", "Diamond Top Hat" },
            new[] { "None", "Round", "Shades", "Visor" },
            new[] { "None", "Bow Tie", "Scarf", "Backpack", "Banana Charm", "Banana Badge", "Creator Banana", "Golden Banana" },
        };
        static readonly int[][] OldPrices =
        {
            new[] { 0, 60, 150, 400, 100, 80, 220, 120, 120, 500, 0, 0, 0 },
            new[] { 0, 70, 120, 250 },
            new[] { 0, 60, 90, 180, 300, 0, 150, 1000 },
        };

        // The designs in CosmeticData add to these lists, or rename and reprice an old item.
        static Cosmetics()
        {
            var names = new List<List<string>>();
            var prices = new List<List<int>>();
            for (int c = 0; c < Categories.Length; c++)
            {
                names.Add(new List<string>(c < OldNames.Length ? OldNames[c] : new[] { "None" }));
                prices.Add(new List<int>(c < OldPrices.Length ? OldPrices[c] : new[] { 0 }));
            }
            foreach (var item in CosmeticBuilder.Items)
            {
                if (item.category >= Categories.Length) continue;   // gifts are not in the shop
                while (names[item.category].Count <= item.index) { names[item.category].Add("?"); prices[item.category].Add(0); }
                names[item.category][item.index] = item.name;
                prices[item.category][item.index] = item.price;
            }
            Names = new string[Categories.Length][];
            Prices = new int[Categories.Length][];
            for (int c = 0; c < Categories.Length; c++) { Names[c] = names[c].ToArray(); Prices[c] = prices[c].ToArray(); }
        }
    }

    /// <summary>Legless monkey with shaped meshes: every limb meets its neighbour at a rounded joint.</summary>
    public class MonkeyAvatar : MonoBehaviour
    {
        Transform head, torso, neck, hat, glasses, extra;
        GummyBear gummy;
        readonly Transform[] shoulderBall = new Transform[2], elbowBall = new Transform[2], wristBall = new Transform[2];
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], hand = new Transform[2];
        bool local;
        int color, hatId, glassesId, extraId, gearId, giftBits;
        bool hasBuddy;
        readonly int[] more = new int[5];   // back, aura, hands, suit, pet
        Color? tint;

        static readonly Color Skin = World.Hex(0xf2c59a), Dark = World.Hex(0x1d1a22), White = Color.white;

        public static MonkeyAvatar Create(string name, bool isLocal)
        {
            var a = new GameObject(name).AddComponent<MonkeyAvatar>();
            a.local = isLocal;
            a.Build();
            return a;
        }

        Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 p, Vector3 s, Color c, Quaternion? r = null)
        {
            return World.Shape(type, parent, p, s, c, false, r).transform;
        }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        const int Sides = 28;

        /// <summary>Spins a side profile (height, radius pairs from bottom to top) into a smooth solid.</summary>
        internal static Mesh Lathe(string key, params Vector2[] profile)
        {
            Mesh mesh;
            if (meshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            var vertices = new Vector3[profile.Length * Sides];
            var triangles = new int[(profile.Length - 1) * Sides * 6];
            int t = 0;
            for (int i = 0; i < profile.Length; i++)
            for (int j = 0; j < Sides; j++)
            {
                float a = j * Mathf.PI * 2f / Sides;
                vertices[i * Sides + j] = new Vector3(Mathf.Cos(a) * profile[i].y, profile[i].x, Mathf.Sin(a) * profile[i].y);
                if (i == profile.Length - 1) continue;
                int v0 = i * Sides + j, v2 = i * Sides + (j + 1) % Sides, v1 = v0 + Sides, v3 = v2 + Sides;
                triangles[t++] = v0; triangles[t++] = v1; triangles[t++] = v2;
                triangles[t++] = v2; triangles[t++] = v1; triangles[t++] = v3;
            }
            mesh = new Mesh { name = "Monkey_" + key, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes[key] = mesh;
            return mesh;
        }

        static Transform Shaped(Mesh mesh, Transform parent, Color color, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = World.Mat(color);
            return go.transform;
        }

        // A limb bone, sized like Unity's cylinder (2 tall, 1 wide) with a muscle bulge and a narrower far end.
        static Mesh Limb(string key, float middle, float end)
        {
            return Lathe(key, new Vector2(-1f, 0.5f), new Vector2(-0.7f, (1f + middle) * 0.255f), new Vector2(-0.4f, middle * 0.5f),
                new Vector2(0f, middle * 0.36f + end * 0.13f), new Vector2(0.4f, (middle + end) * 0.25f),
                new Vector2(0.7f, end * 0.52f), new Vector2(1f, end * 0.5f));
        }

        public void SetLook(int furColor, int hatIndex, int glassesIndex, int extraIndex, int ownerGear = 0, bool buddy = false,
            int back = 0, int aura = 0, int hands = 0, int suit = 0, int pet = 0, int gifts = 0)
        {
            bool same = gifts == giftBits && back == more[0] && aura == more[1] && hands == more[2] && suit == more[3] && pet == more[4];
            if (same && furColor == color && hatIndex == hatId && glassesIndex == glassesId && extraIndex == extraId && ownerGear == gearId && buddy == hasBuddy) return;
            color = furColor; hatId = hatIndex; glassesId = glassesIndex; extraId = extraIndex; gearId = ownerGear; hasBuddy = buddy;
            more[0] = back; more[1] = aura; more[2] = hands; more[3] = suit; more[4] = pet; giftBits = gifts;
            Build();
        }

        /// <summary>Temporary fur override used to mark "it" and infected players.</summary>
        public Vector3 HeadPosition { get { return head.position; } }

        bool hidden;
        public float Size = 1f;   // looks only

        public void SetHidden(bool value)
        {
            hidden = value;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = !hidden;
        }

        public void SetTint(Color? c)
        {
            if (tint == c) return;
            tint = c;
            Build();
        }

        void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                {
                var child = transform.GetChild(i);   // keep the name tag and the voice speaker
                if (child.GetComponent<TextMesh>() == null && child.GetComponent<AudioSource>() == null)
                    DestroyImmediate(child.gameObject);
            }
            Color f = tint ?? Cosmetics.Fur(color);
            // Solid Gold covers the skin as well as the fur. Game marks such as "it" still show through.
            bool golden = tint == null && color == Cosmetics.GoldFur;
            Color skin = golden ? World.Hex(0xffd447) : Skin;
            const PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;

            head = Group("Head", transform);
            Part(S, head, Vector3.zero, new Vector3(0.34f, 0.32f, 0.3f), f);
            Part(S, head, new Vector3(0, -0.02f, 0.1f), new Vector3(0.26f, 0.22f, 0.12f), skin);
            Part(S, head, new Vector3(0, -0.07f, 0.15f), new Vector3(0.18f, 0.12f, 0.1f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(S, head, new Vector3(s * 0.18f, 0.03f, 0), new Vector3(0.13f, 0.13f, 0.05f), f);
                Part(S, head, new Vector3(s * 0.19f, 0.03f, 0.02f), new Vector3(0.07f, 0.07f, 0.03f), skin);
                Part(S, head, new Vector3(s * 0.065f, 0.035f, 0.16f), Vector3.one * 0.055f, White);
                Part(S, head, new Vector3(s * 0.065f, 0.035f, 0.187f), Vector3.one * 0.028f, Dark);
                Part(S, head, new Vector3(s * 0.058f, 0.045f, 0.2f), Vector3.one * 0.009f, White);                // eye shine
                Part(S, head, new Vector3(s * 0.068f, 0.092f, 0.14f), new Vector3(0.085f, 0.024f, 0.05f), f,     // brow
                    Quaternion.Euler(0, 0, -s * 10));
                Part(S, head, new Vector3(s * 0.022f, -0.045f, 0.197f), new Vector3(0.018f, 0.012f, 0.012f), Dark);  // nostril
                Part(S, head, new Vector3(s * 0.11f, -0.04f, 0.09f), new Vector3(0.1f, 0.1f, 0.08f), f);          // cheek fur
                Part(C, head, new Vector3(s * 0.022f, -0.092f, 0.197f), new Vector3(0.048f, 0.008f, 0.008f), Dark,  // smile
                    Quaternion.Euler(0, 0, s * 18));
            }
            bool beanie = (giftBits & Cosmetics.ApeBeanie) != 0;   // worn instead of your hat
            if (hatId == 0 && !beanie)
            for (int k = -1; k <= 1; k++)   // hair tuft
                Part(S, head, new Vector3(k * 0.035f, 0.17f - Mathf.Abs(k) * 0.012f, 0.03f), new Vector3(0.035f, 0.09f, 0.035f), f,
                    Quaternion.Euler(15, 0, -k * 28));
            hat = Group("Hat", head);
            switch (beanie ? 0 : hatId)
            {
                case 1:
                    Part(S, hat, new Vector3(0, 0.12f, 0), new Vector3(0.28f, 0.16f, 0.28f), World.Hex(0xd63a3a));
                    Part(C, hat, new Vector3(0, 0.12f, 0.17f), new Vector3(0.18f, 0.02f, 0.12f), World.Hex(0xd63a3a));
                    break;
                case 5:
                    Part(S, hat, new Vector3(0.04f, 0.18f, 0), new Vector3(0.26f, 0.03f, 0.14f), World.Hex(0x4fbf3f), Quaternion.Euler(0, 25, 15));
                    Part(Y, hat, new Vector3(-0.05f, 0.17f, 0), new Vector3(0.02f, 0.04f, 0.02f), World.Hex(0x2f7a28));
                    break;
                case 7:   // red cap with a film clapperboard
                    Cap(hat, World.Hex(0xd63a3a));
                    var clap = Group("Clapper", hat);
                    clap.localPosition = new Vector3(0, 0.15f, 0.134f);
                    clap.localRotation = Quaternion.Euler(-24, 0, 0);
                    Clapper(clap);
                    break;
                case 8:   // black cap with a music note
                    Cap(hat, Dark);
                    var note = Group("Note", hat);
                    note.localPosition = new Vector3(0, 0.15f, 0.138f);
                    note.localRotation = Quaternion.Euler(-24, 0, 0);
                    Part(S, note, new Vector3(-0.012f, -0.022f, 0), new Vector3(0.034f, 0.026f, 0.014f), World.Hex(0x9b5cff));
                    Part(C, note, new Vector3(0.002f, 0.004f, 0), new Vector3(0.008f, 0.056f, 0.008f), World.Hex(0x9b5cff));
                    Part(C, note, new Vector3(0.015f, 0.024f, 0), new Vector3(0.03f, 0.012f, 0.008f), World.Hex(0x35e08a),
                        Quaternion.Euler(0, 0, -30));
                    break;
                case 9:   // golden creator headphones with a microphone
                    var gold = World.Hex(0xffc629);
                    for (int i = 0; i < 12; i++)
                    {
                        float from = i * 15f * Mathf.Deg2Rad, to = (i + 1) * 15f * Mathf.Deg2Rad;
                        Segment(Shaped(Limb("band", 1f, 1f), hat, gold, "Band"), new Vector3(Mathf.Cos(from) * 0.2f, 0.03f + Mathf.Sin(from) * 0.145f, 0),
                            new Vector3(Mathf.Cos(to) * 0.2f, 0.03f + Mathf.Sin(to) * 0.145f, 0), 0.028f, true);
                        Part(S, hat, new Vector3(Mathf.Cos(to) * 0.2f, 0.03f + Mathf.Sin(to) * 0.145f, 0), Vector3.one * 0.028f, gold);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part(S, hat, new Vector3(s * 0.195f, 0.025f, 0), new Vector3(0.07f, 0.13f, 0.11f), gold);
                        Part(S, hat, new Vector3(s * 0.225f, 0.025f, 0), new Vector3(0.03f, 0.07f, 0.06f), World.Hex(0xfff0a8));
                    }
                    Segment(Shaped(Limb("band", 1f, 1f), hat, gold, "Boom"), new Vector3(0.21f, -0.01f, 0.02f),
                        new Vector3(0.11f, -0.1f, 0.18f), 0.014f, true);
                    Part(S, hat, new Vector3(0.11f, -0.1f, 0.18f), Vector3.one * 0.038f, Dark);
                    break;
            }
            if (!beanie && OwnerGear.IsOwnerHat(hatId)) OwnerGear.Hat(hat, hatId);
            glasses = Group("Glasses", head);
            if (glassesId == 1 || glassesId == 2)
            {
                var lens = glassesId == 1 ? World.Hex(0x9fdcff) : Dark;
                for (int s = -1; s <= 1; s += 2)
                    Part(glassesId == 1 ? S : C, glasses, new Vector3(s * 0.068f, 0.035f, 0.198f), new Vector3(0.085f, 0.065f, 0.012f), lens);
                Part(C, glasses, new Vector3(0, 0.045f, 0.2f), new Vector3(0.06f, 0.012f, 0.008f), Dark);
            }
            else if (glassesId == 3)
                Part(C, glasses, new Vector3(0, 0.04f, 0.19f), new Vector3(0.26f, 0.06f, 0.04f), World.Hex(0x36f2ff));

            torso = Group("Torso", transform);
            var chest = Shaped(Lathe("torso", new Vector2(-0.262f, 0f), new Vector2(-0.255f, 0.05f), new Vector2(-0.235f, 0.09f),
                new Vector2(-0.2f, 0.118f), new Vector2(-0.16f, 0.132f), new Vector2(-0.1f, 0.138f), new Vector2(-0.05f, 0.145f),
                new Vector2(0f, 0.165f), new Vector2(0.06f, 0.185f), new Vector2(0.11f, 0.187f), new Vector2(0.15f, 0.173f),
                new Vector2(0.185f, 0.135f), new Vector2(0.208f, 0.075f), new Vector2(0.215f, 0f)), torso, f, "Chest");
            chest.localScale = new Vector3(1f, 1f, 0.78f);
            // Curled tail, starting inside the lower back.
            Vector3 previous = new Vector3(0, -0.18f, -0.07f);
            for (int i = 1; i <= 12; i++)
            {
                float a = i * 0.38f, radius = 0.17f - i * 0.006f;
                Vector3 next = new Vector3(0, -0.2f - Mathf.Sin(a) * radius * 0.6f + i * 0.012f,
                    -0.07f - (1f - Mathf.Cos(a)) * radius);
                float width = 0.065f - i * 0.0035f;
                Segment(Shaped(Limb("tail", 1f, 0.9f), torso, f, "Tail"), previous, next, width, true);
                Part(S, torso, next, Vector3.one * width * 0.92f, f);
                previous = next;
            }
            neck = Shaped(Limb("neck", 0.95f, 0.9f), transform, f, "Neck");
            Part(S, torso, new Vector3(0, -0.02f, 0.08f), new Vector3(0.25f, 0.3f, 0.14f), skin);
            extra = Group("Extra", torso);
            if (extraId == 1)
            {
                for (int s = -1; s <= 1; s += 2)
                    Part(C, extra, new Vector3(s * 0.045f, 0.14f, 0.15f), new Vector3(0.07f, 0.05f, 0.03f), World.Hex(0xd63a3a), Quaternion.Euler(0, 0, s * 20));
            }
            else if (extraId == 2)
            {
                Part(Y, extra, new Vector3(0, 0.18f, 0), new Vector3(0.3f, 0.035f, 0.26f), World.Hex(0x2fae6b));
                Part(C, extra, new Vector3(0.08f, 0.04f, 0.15f), new Vector3(0.07f, 0.22f, 0.03f), World.Hex(0x2fae6b));
            }
            else if (extraId == 3)
                Part(C, extra, new Vector3(0, 0.02f, -0.19f), new Vector3(0.24f, 0.28f, 0.13f), World.Hex(0x3567d6));
            else if (extraId == 4)
                Part(S, extra, new Vector3(0, 0.06f, 0.17f), new Vector3(0.05f, 0.13f, 0.04f), World.Hex(0xffdd33), Quaternion.Euler(0, 0, 30));

            if (extraId == 5)   // banana badge, high on one side of the chest (on the right as you face the monkey)
            {
                var badge = BananaBrushes.Create(extra);
                badge.localPosition = new Vector3(-0.075f, -0.007f, 0.147f);
                badge.localRotation = Quaternion.Euler(0, -20, 0);          // follows the curve of the chest
                badge.localScale = new Vector3(0.38f, 0.38f, 0.15f);
            }

            if (extraId == 6)   // a banana with a film clapperboard sticker
            {
                var creator = BananaBrushes.Create(extra, false);
                creator.localPosition = new Vector3(-0.075f, -0.007f, 0.147f);
                creator.localRotation = Quaternion.Euler(0, -20, 0);
                creator.localScale = new Vector3(0.38f, 0.38f, 0.15f);
                var sticker = Group("Sticker", creator);
                sticker.localPosition = new Vector3(0, 0.14f, 0.074f);
                sticker.localScale = new Vector3(1.5f, 1.5f, 1f);
                Clapper(sticker);
            }

            if (extraId == 7)   // the brush banana in solid gold, with sparkles
            {
                var goldBanana = BananaBrushes.Create(extra, true, true);
                goldBanana.localPosition = new Vector3(-0.075f, -0.007f, 0.147f);
                goldBanana.localRotation = Quaternion.Euler(0, -20, 0);
                goldBanana.localScale = new Vector3(0.38f, 0.38f, 0.15f);
                Sparkle(extra, new Vector3(-0.155f, 0.12f, 0.145f), 0.042f);
                Sparkle(extra, new Vector3(0.0f, 0.085f, 0.165f), 0.028f);
                Sparkle(extra, new Vector3(-0.135f, 0.0f, 0.15f), 0.024f);
            }

            for (int i = 0; i < 2; i++)
            {
                upper[i] = Shaped(Limb("upper", 1.08f, 0.72f), transform, f, "UpperArm");
                lower[i] = Shaped(Limb("lower", 1.15f, 0.62f), transform, f, "Forearm");
                shoulderBall[i] = Part(S, transform, Vector3.zero, Vector3.one * 0.145f, f);
                elbowBall[i] = Part(S, transform, Vector3.zero, Vector3.one * 0.09f, f);
                wristBall[i] = Part(S, transform, Vector3.zero, Vector3.one * 0.075f, f);
                hand[i] = Group("Hand", transform);
                float side = i == 0 ? -1 : 1;
                Part(S, hand[i], new Vector3(0, 0, -0.01f), new Vector3(0.12f, 0.065f, 0.13f), f);             // back of hand
                Part(S, hand[i], new Vector3(0, -0.018f, -0.005f), new Vector3(0.1f, 0.045f, 0.11f), skin);    // palm
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 root = new Vector3(k * 0.036f, 0, 0.035f), knuckle = root + new Vector3(k * 0.008f, 0.004f, 0.045f),
                        tip = knuckle + new Vector3(k * 0.004f, -0.022f, 0.03f);
                    Finger(hand[i], f, root, knuckle, 0.036f);
                    Finger(hand[i], skin, knuckle, tip, 0.031f);
                }
                Vector3 thumbRoot = new Vector3(-side * 0.04f, -0.01f, -0.02f), thumbMid = new Vector3(-side * 0.08f, -0.015f, 0.01f);
                Finger(hand[i], f, thumbRoot, thumbMid, 0.042f);
                Finger(hand[i], skin, thumbMid, new Vector3(-side * 0.082f, -0.028f, 0.045f), 0.036f);
            }

            if (hasBuddy) Buddy.Create(torso, new Vector3(0.23f, 0.137f, 0.015f), f, skin);

            if (golden)   // make the gold shine
                foreach (var r in GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.GetComponent<TextMesh>() != null) continue;
                    var c = r.sharedMaterial.color;
                    if (c == f || c == skin) r.sharedMaterial = World.Gold(c);
                }

            if (golden)   // kept on the body, so they never flash in front of your own eyes
            {
                Sparkle(torso, new Vector3(-0.23f, 0.12f, 0.08f), 0.06f);
                Sparkle(torso, new Vector3(0.21f, -0.04f, 0.12f), 0.045f);
                Sparkle(torso, new Vector3(0.09f, -0.2f, 0.13f), 0.035f);
            }

            OwnerGear.Wear(gearId, head, torso);

            // Shop cosmetics go on last, so a suit recolours the monkey and never the things it wears.
            // Suits and auras are left off while marked "it", so the mark stays easy to see.
            CosmeticBuilder.Wear(Cosmetics.Suit, tint == null ? more[3] : 0, head, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Hat, beanie ? 0 : hatId, hat, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Face, glassesId, glasses, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Back, more[0], head, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Aura, tint == null ? more[1] : 0, head, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Hands, more[2], head, torso, hand, f, skin, local);
            CosmeticBuilder.Wear(Cosmetics.Pet, more[4], head, torso, hand, f, skin, local);
            for (int g = 0; g < Cosmetics.GiftNames.Length; g++)
                if ((giftBits & (1 << g)) != 0)
                    CosmeticBuilder.Wear(Cosmetics.Gift, g + 1, head, torso, hand, f, skin, local);
            gummy = GetComponentInChildren<GummyBear>();
            if (gummy != null) gummy.arm = lower[0];

            // Skip shadows for tiny details; with a full room they are not worth the frame time.
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                if (r.GetComponent<TextMesh>() == null && r.bounds.size.magnitude < 0.08f) r.shadowCastingMode = ShadowCastingMode.Off;

            // Your own head would block the camera, but should still appear in your shadow.
            if (local)
            {
                foreach (var r in head.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                neck.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            if (hidden) SetHidden(true);

        }

        static void Cap(Transform hat, Color color)
        {
            Part(PrimitiveType.Sphere, hat, new Vector3(0, 0.12f, 0), new Vector3(0.28f, 0.16f, 0.28f), color);
            Part(PrimitiveType.Cube, hat, new Vector3(0, 0.12f, 0.17f), new Vector3(0.18f, 0.02f, 0.12f), color);
        }

        static void Sparkle(Transform parent, Vector3 at, float size)
        {
            var star = new GameObject("Sparkle").transform;
            star.SetParent(parent, false);
            star.localPosition = at;
            var color = World.Hex(0xfff7c2);
            Part(PrimitiveType.Sphere, star, Vector3.zero, new Vector3(size, size * 0.16f, size * 0.16f), color);
            Part(PrimitiveType.Sphere, star, Vector3.zero, new Vector3(size * 0.16f, size, size * 0.16f), color);
            foreach (var r in star.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = World.Mat(color, 0.8f);
            star.gameObject.AddComponent<Twinkle>().phase = at.x * 40f;
        }

        static void Clapper(Transform parent)
        {
            const PrimitiveType C = PrimitiveType.Cube;
            Part(C, parent, new Vector3(0, -0.008f, 0), new Vector3(0.066f, 0.04f, 0.01f), Dark);
            Part(C, parent, new Vector3(0, 0.022f, 0), new Vector3(0.07f, 0.015f, 0.011f), White, Quaternion.Euler(0, 0, 9));
            for (int k = -1; k <= 1; k++)
                Part(C, parent, new Vector3(k * 0.022f, 0.022f + k * 0.0035f, 0.002f), new Vector3(0.008f, 0.018f, 0.011f), Dark,
                    Quaternion.Euler(0, 0, -25));
            Part(C, parent, new Vector3(0, -0.008f, 0.002f), new Vector3(0.046f, 0.006f, 0.01f), White);
        }

        /// <summary>A finger bone with rounded ends, so bones always meet.</summary>
        static void Finger(Transform hand, Color color, Vector3 a, Vector3 b, float width)
        {
            Segment(Shaped(Limb("finger", 1f, 0.85f), hand, color, "Finger"), a, b, width, true);
            Part(PrimitiveType.Sphere, hand, a, Vector3.one * width, color);
            Part(PrimitiveType.Sphere, hand, b, Vector3.one * width * 0.85f, color);
        }

        static void Segment(Transform t, Vector3 a, Vector3 b, float width, bool inParent = false)
        {
            Vector3 d = b - a;
            Quaternion turn = d.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, d.normalized) : Quaternion.identity;
            if (inParent) { t.localPosition = (a + b) * 0.5f; t.localRotation = turn; }
            else { t.position = (a + b) * 0.5f; t.rotation = turn; }
            t.localScale = new Vector3(width, Mathf.Max(0.01f, d.magnitude * 0.5f), width);
        }

        public void SetPose(Vector3 headPos, Quaternion headRot, Vector3 leftPos, Quaternion leftRot, Vector3 rightPos, Quaternion rightRot)
        {
            head.SetPositionAndRotation(headPos, headRot);
            head.localScale = torso.localScale = hand[0].localScale = hand[1].localScale = Vector3.one * Size;
            Quaternion yaw = Quaternion.Euler(0, headRot.eulerAngles.y, 0);
            torso.SetPositionAndRotation(headPos + (Vector3.down * 0.35f - yaw * Vector3.forward * 0.05f) * Size, yaw);
            // The neck always reaches from the chest into the head, however the head is tilted.
            Segment(neck, torso.TransformPoint(new Vector3(0, 0.14f, 0)), headPos + headRot * new Vector3(0, -0.07f, -0.02f) * Size,
                0.14f * Size);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                Quaternion handRot = i == 0 ? leftRot : rightRot;
                hand[i].SetPositionAndRotation(i == 0 ? leftPos : rightPos, handRot);
                Vector3 shoulder = torso.TransformPoint(new Vector3(side * 0.165f, 0.09f, 0));
                Vector3 wrist = hand[i].position - handRot * Vector3.forward * 0.055f * Size;
                // Two-bone IK with a bend towards the outside and down.
                Vector3 to = wrist - shoulder;
                float bone = Mathf.Max(0.36f * Size, to.magnitude * 0.5f);   // stretches for long arms
                float half = to.magnitude * 0.5f;
                float bend = Mathf.Sqrt(Mathf.Max(0, bone * bone - half * half));
                Vector3 pole = Vector3.ProjectOnPlane(yaw * new Vector3(side, -0.6f, -0.4f), to).normalized;
                Vector3 elbow = shoulder + to * 0.5f + pole * bend;
                Segment(upper[i], shoulder, elbow, 0.125f * Size);
                Segment(lower[i], elbow, wrist, 0.095f * Size);
                shoulderBall[i].position = shoulder;
                elbowBall[i].position = elbow;
                wristBall[i].position = wrist;
                shoulderBall[i].localScale = Vector3.one * 0.145f * Size;
                elbowBall[i].localScale = Vector3.one * 0.092f * Size;
                wristBall[i].localScale = Vector3.one * 0.065f * Size;
            }
            if (gummy != null) gummy.Follow(hand[0].up, Size);
            }
        }
    }
