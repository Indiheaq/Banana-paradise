using UnityEngine;

namespace Branchbound
{
    /// <summary>The owner room and the two hammers. The server re-checks every kick and ban.</summary>
    public class OwnerTools
    {
        static readonly Vector3 RoomCentre = new Vector3(0, 40, 0);   // high above every map
        readonly GameManager game;
        GameObject room, hammer;
        int held;            // 0 none, 1 kick, 2 ban, 3 tester
        Vector3 lastHead;
        float cooldown;

        public OwnerTools(GameManager game) { this.game = game; }

        public void EnterRoom()
        {
            if (!game.IsOwner) return;
            if (room == null) Build();
            game.Rig.NoClip = false;
            game.Rig.Teleport(RoomCentre + new Vector3(0, 1.2f, -1.5f), 0);
            game.Rig.Locomotion.velocity = Vector3.zero;
        }

        void Build()
        {
            room = new GameObject("OwnerRoom");
            var t = room.transform;
            Color wall = World.Hex(0x2a1f45), gold = World.Hex(0xffc933);
            World.Box(t, RoomCentre + Vector3.down * 0.5f, new Vector3(8, 1, 8), wall);
            World.Box(t, RoomCentre + Vector3.up * 4.5f, new Vector3(8, 1, 8), wall);
            for (int s = -1; s <= 1; s += 2)
            {
                World.Box(t, RoomCentre + new Vector3(s * 4, 2, 0), new Vector3(0.5f, 4, 8), wall);
                World.Box(t, RoomCentre + new Vector3(0, 2, s * 4), new Vector3(8, 4, 0.5f), wall);
                World.Box(t, RoomCentre + new Vector3(s * 3.7f, 0.05f, 0), new Vector3(0.1f, 0.1f, 7), gold, false, 0, 1f);
            }
            World.Label(t, RoomCentre + new Vector3(0, 2.5f, 3.6f), "OWNER ROOM", 0.5f, gold);
            TouchButton.Create(t, RoomCentre + new Vector3(-0.6f, 0.9f, -0.8f), new Vector2(0.7f, 0.3f), "KICK HAMMER",
                World.Hex(0x2f6fd6), () => Equip(1));
            TouchButton.Create(t, RoomCentre + new Vector3(0.6f, 0.9f, -0.8f), new Vector2(0.7f, 0.3f), "BAN HAMMER",
                World.Hex(0xc8434a), () => Equip(2));
            TouchButton.Create(t, RoomCentre + new Vector3(0, 0.5f, -0.8f), new Vector2(1.3f, 0.3f), "UNLOCK ALL COSMETICS",
                World.Hex(0xc08a12), () => game.UnlockEverything());
            Physics.SyncTransforms();
        }

        /// <summary>Picking the hammer you already hold puts it away.</summary>
        public void Equip(int kind)
        {
            if (!game.IsOwner) return;
            int next = held == kind ? 0 : kind;
            Drop();
            held = next;
            if (held == 0) return;
            hammer = BuildHammer(held);
            lastHead = Vector3.zero;
            cooldown = 0.8f;
            game.Hud.Toast(held == 1 ? "Kick hammer: swing to kick" : held == 2 ? "Ban hammer: swing to ban for 3 days"
                : "Tester hammer: swing to give or remove Tester");
        }

        static Color Spark(int kind) { return World.Hex(kind == 1 ? 0x35c8ff : kind == 2 ? 0xff3b30 : 0x4dff9a); }

        static GameObject BuildHammer(int kind)
        {
            var root = new GameObject("Hammer");
            var t = root.transform;
            const PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;
            Color metal = World.Hex(kind == 1 ? 0x2563c9 : kind == 2 ? 0x9e1b24 : 0x1f8a55);
            Color trim = World.Hex(0xffc933), wood = World.Hex(0x6b3d1f), leather = World.Hex(0x2b1a10), spark = Spark(kind);
            var alongHandle = Quaternion.Euler(90, 0, 0);
            var alongHead = Quaternion.Euler(0, 0, 90);

            World.Shape(Y, t, new Vector3(0, 0, 0.21f), new Vector3(0.048f, 0.23f, 0.048f), wood, false, alongHandle);
            for (int i = 0; i < 5; i++)   // grip wrap
                World.Shape(Y, t, new Vector3(0, 0, 0.02f + i * 0.033f), new Vector3(0.058f, 0.01f, 0.058f), leather, false, alongHandle);
            World.Shape(S, t, new Vector3(0, 0, -0.03f), Vector3.one * 0.075f, trim, false);

            var head = new Vector3(0, 0, 0.47f);
            World.Shape(Y, t, head, new Vector3(0.19f, 0.17f, 0.19f), metal, false, alongHead);
            World.Shape(Y, t, head, new Vector3(0.21f, 0.028f, 0.21f), trim, false, alongHead);
            for (int s = -1; s <= 1; s += 2)
            {
                var end = head + Vector3.right * s * 0.175f;
                World.Shape(Y, t, end, new Vector3(0.23f, 0.022f, 0.23f), trim, false, alongHead);
                World.Shape(S, t, end + Vector3.right * s * 0.022f, new Vector3(0.05f, 0.13f, 0.13f), spark, false, null, 0.9f);
                // A lightning bolt sign on each half of the head.
                var sign = head + new Vector3(s * 0.085f, 0.097f, 0);
                World.Shape(C, t, sign + new Vector3(0.008f, 0, 0.03f), new Vector3(0.022f, 0.008f, 0.07f), spark, false,
                    Quaternion.Euler(0, 30, 0), 1f);
                World.Shape(C, t, sign, new Vector3(0.05f, 0.008f, 0.018f), spark, false, Quaternion.Euler(0, 15, 0), 1f);
                World.Shape(C, t, sign + new Vector3(-0.008f, 0, -0.03f), new Vector3(0.022f, 0.008f, 0.07f), spark, false,
                    Quaternion.Euler(0, 30, 0), 1f);
            }
            Lightning.Around(t, head, spark);
            return root;
        }

        void Drop()
        {
            if (hammer != null) Object.Destroy(hammer);
            held = 0;
        }

        public void Clear()
        {
            Drop();
            if (room == null) return;
            Object.Destroy(room);
            room = null;
            if (game.Rig.HeadPosition.y > 30) game.Rig.Respawn();
        }

        public void Tick(float dt)
        {
            if (hammer == null) return;
            var rig = game.Rig;
            hammer.transform.SetPositionAndRotation(rig.HandPosition(1), rig.HandRotation(1));
            Vector3 tip = hammer.transform.TransformPoint(new Vector3(0, 0, 0.47f));
            // Swing speed is measured relative to your body, so flying into someone does not count.
            Vector3 relative = tip - rig.HeadPosition;
            float speed = lastHead == Vector3.zero ? 0 : (relative - lastHead).magnitude / dt;
            lastHead = relative;
            cooldown -= dt;
            if (cooldown > 0 || speed < 1.5f) return;
            foreach (var pair in game.Others.All)
            {
                Vector3 head = pair.Value.avatar.HeadPosition;
                if (Vector3.Distance(tip, head) > 0.4f && Vector3.Distance(tip, head + Vector3.down * 0.35f) > 0.4f) continue;
                game.OwnerAction(pair.Key, held == 2, false, held == 3 ? 16 : 0);
                Lightning.Strike(head, Spark(held));
                rig.Source.Haptic(1, 1f);
                cooldown = 1f;
                break;
            }
        }
    }
}
