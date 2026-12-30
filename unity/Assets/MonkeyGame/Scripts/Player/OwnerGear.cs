using UnityEngine;
using UnityEngine.Rendering;

namespace Branchbound
{
    /// <summary>Cosmetics only the owner can wear. The server strips them from everyone else.</summary>
    public static class OwnerGear
    {
        public const int Wings = 1, Badge = 2, YellowGlow = 4, GodAura = 8, All = 15;
        public const int FirstHat = 10, LastHat = 12;   // these hats belong to the owner
        public static bool IsOwnerHat(int hat) { return hat >= FirstHat && hat <= LastHat; }

        static readonly Color Gold = new Color(1f, 0.71f, 0f), PaleGold = new Color(1f, 0.83f, 0.28f);

        static GameObject Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Material material, Quaternion? turn = null)
        {
            var go = World.Shape(type, parent, at, size, Color.white, false, turn);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static Transform Group(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        public static void Hat(Transform hat, int id)
        {
            var gold = World.Gold(Gold);
            const PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;
            if (id == 10)   // Owner Crown
            {
                Part(Y, hat, new Vector3(0, 0.165f, 0), new Vector3(0.25f, 0.032f, 0.25f), gold);
                Color[] gems = { World.Hex(0xe0243a), World.Hex(0x1e6bff), World.Hex(0x22c55e) };
                for (int i = 0; i < 8; i++)
                {
                    var around = Quaternion.Euler(0, i * 45, 0);
                    float tall = i % 2 == 0 ? 0.11f : 0.075f;
                    Part(C, hat, around * new Vector3(0, 0.19f + tall * 0.4f, 0.11f), new Vector3(0.032f, tall, 0.022f), gold, around);
                    Part(S, hat, around * new Vector3(0, 0.19f + tall * 0.9f, 0.11f), Vector3.one * 0.032f, World.Gold(PaleGold));
                    Part(S, hat, around * new Vector3(0, 0.165f, 0.126f), new Vector3(0.028f, 0.038f, 0.014f),
                        World.Mat(gems[i % 3], 0.5f), around);
                }
            }
            else if (id == 11)   // Golden Banana Hat
            {
                var banana = BananaBrushes.Create(hat, false, true);
                banana.localPosition = new Vector3(-0.17f, 0.195f, 0);
                banana.localRotation = Quaternion.Euler(0, 0, -90);
                banana.localScale = Vector3.one * 0.95f;
            }
            else if (id == 12)   // Diamond Top Hat
            {
                var diamond = World.Shine(World.Hex(0xbfefff), new Color(0.35f, 0.55f, 0.85f), Color.white);
                Part(Y, hat, new Vector3(0, 0.15f, 0), new Vector3(0.36f, 0.012f, 0.36f), diamond);
                Part(Y, hat, new Vector3(0, 0.27f, 0), new Vector3(0.23f, 0.11f, 0.23f), diamond);
                Part(Y, hat, new Vector3(0, 0.18f, 0), new Vector3(0.24f, 0.022f, 0.24f), gold);
                for (int i = 0; i < 8; i++)
                {
                    var around = Quaternion.Euler(0, i * 45, 0);
                    Part(C, hat, around * new Vector3(0, 0.18f, 0.122f), Vector3.one * 0.03f, diamond, around * Quaternion.Euler(0, 0, 45));
                }
            }
        }

        public static void Wear(int gear, Transform head, Transform torso)
        {
            var gold = World.Gold(Gold);
            const PrimitiveType S = PrimitiveType.Sphere, Y = PrimitiveType.Cylinder;
            if ((gear & Wings) != 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var wing = Group("Wing", torso, new Vector3(side * 0.06f, 0.08f, -0.15f));
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = (62f - i * 15f) * Mathf.Deg2Rad, length = 0.46f - i * 0.03f;
                        var along = new Vector3(side * Mathf.Cos(angle), Mathf.Sin(angle), 0);
                        Part(S, wing, along * length * 0.5f + Vector3.back * i * 0.004f, new Vector3(length, 0.085f, 0.022f),
                            i % 2 == 0 ? gold : World.Gold(PaleGold), Quaternion.FromToRotation(Vector3.right, along));
                    }
                    Part(S, wing, new Vector3(side * 0.09f, 0.07f, 0.005f), new Vector3(0.2f, 0.14f, 0.05f), gold);
                    var flap = wing.gameObject.AddComponent<Flap>();
                    flap.side = side;
                }
            }
            if ((gear & Badge) != 0)
            {
                // On the other side from the banana badges, so both can be worn.
                var badge = Group("OwnerBadge", torso, new Vector3(0.08f, 0.07f, 0.142f));
                badge.localRotation = Quaternion.Euler(0, 24, 0);
                var flat = Quaternion.Euler(90, 0, 0);
                Part(Y, badge, Vector3.zero, new Vector3(0.11f, 0.007f, 0.11f), gold, flat);
                Part(Y, badge, new Vector3(0, 0, 0.004f), new Vector3(0.088f, 0.006f, 0.088f), World.Gold(PaleGold), flat);
                var dark = World.Mat(World.Hex(0x4a2e00));
                for (int i = 0; i < 5; i++)   // five-point star
                {
                    var turn = Quaternion.Euler(0, 0, i * 72);
                    Part(S, badge, new Vector3(0, 0.008f, 0.012f) + turn * new Vector3(0, 0.011f, 0), new Vector3(0.01f, 0.03f, 0.006f), dark, turn);
                }
                var label = World.Label(badge, new Vector3(0, -0.026f, 0.013f), "OWNER", 0.018f, World.Hex(0x4a2e00));
                label.transform.localRotation = Quaternion.Euler(0, 180, 0);   // readable from the front
            }
            if ((gear & YellowGlow) != 0)
                Glow(torso, new Vector3(0, 0.02f, 0), new Vector3(0.78f, 0.9f, 0.62f), new Color(1f, 0.92f, 0.1f, 0.65f));
            if ((gear & GodAura) != 0)
            {
                Glow(torso, new Vector3(0, 0.08f, 0), new Vector3(1.05f, 1.25f, 0.9f), new Color(1f, 0.72f, 0.15f, 0.6f));
                var halo = Group("Halo", head, new Vector3(0, 0.29f, 0));
                for (int i = 0; i < 20; i++)
                {
                    var around = Quaternion.Euler(0, i * 18, 0);
                    Part(S, halo, around * new Vector3(0, 0, 0.13f), new Vector3(0.05f, 0.022f, 0.022f), World.Mat(World.Hex(0xfff1a0), 0.9f), around);
                }
                var orbit = Group("Orbit", torso, new Vector3(0, -0.06f, 0));
                for (int i = 0; i < 8; i++)
                {
                    var star = Group("Star", orbit, Quaternion.Euler(0, i * 45, 0) * new Vector3(0, i % 2 * 0.14f, 0.44f));
                    var light = World.Mat(World.Hex(0xfff7c2), 0.9f);
                    Part(S, star, Vector3.zero, new Vector3(0.055f, 0.01f, 0.01f), light);
                    Part(S, star, Vector3.zero, new Vector3(0.01f, 0.055f, 0.01f), light);
                    star.gameObject.AddComponent<Twinkle>().phase = i * 0.8f;
                }
                orbit.gameObject.AddComponent<Orbit>();
            }
        }

        static void Glow(Transform parent, Vector3 at, Vector3 size, Color color)
        {
            var material = new Material(Resources.Load<Shader>("BranchboundAura"));
            material.color = color;
            var go = Part(PrimitiveType.Sphere, parent, at, size, material);
            go.name = "Aura";
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
