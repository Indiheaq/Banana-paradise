using UnityEngine;
using UnityEngine.XR;

namespace Branchbound
{
    /// <summary>The local player: camera, input, arm locomotion and own avatar.</summary>
    public class PlayerRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public PlayerInputSource Source { get; private set; }
        public MonkeyAvatar Avatar { get; private set; }
        public readonly ArmLocomotion Locomotion = new ArmLocomotion();
        public RigInput Pose;
        public bool Frozen;
        public float TotalTurned;
        public bool Fly, NoClip, SpeedBoost, LongArms;   // owner powers
        public bool GodMode;
        public float SpeedScale = 1f;                     // set by /speed

        public void ClearPowers()
        {
            bool stuck = NoClip;
            Fly = NoClip = SpeedBoost = LongArms = GodMode = false;
            if (stuck) Respawn();
        }

        readonly Vector3[] targets = new Vector3[2];
        readonly bool[] active = new bool[2], grip = new bool[2], wasTouching = new bool[2];
        bool needsReset = true;
        Vector3 spawn;
        float killY = -10;

        public Vector3 HeadPosition { get { return transform.TransformPoint(Pose.headPosition); } }
        public Quaternion HeadRotation { get { return transform.rotation * Pose.headRotation; } }
        public Vector3 HandPosition(int i) { return Locomotion.hands[i].position; }
        public Quaternion HandRotation(int i) { return transform.rotation * (i == 0 ? Pose.left.rotation : Pose.right.rotation); }

        public static PlayerRig Create()
        {
            var rig = new GameObject("PlayerRig").AddComponent<PlayerRig>();
            var cam = new GameObject("Head") { tag = "MainCamera" };
            cam.transform.SetParent(rig.transform, false);
            rig.Cam = cam.AddComponent<Camera>();
            rig.Cam.nearClipPlane = 0.05f;
            rig.Cam.farClipPlane = 250f;
            cam.AddComponent<AudioListener>();

            bool vr = XRSettings.isDeviceActive;
            if (vr)
            {
                rig.Source = new XRInputSource();
                XRDevice.DisableAutoXRCameraTracking(rig.Cam, true);   // the rig applies the head pose itself
            }
            else
            {
                rig.Source = Application.isMobilePlatform ? (PlayerInputSource)new TouchInputSource() : new DesktopInputSource();
                rig.Cam.fieldOfView = 80;
            }
            rig.Pose.headPosition = new Vector3(0, 1.2f, 0);
            rig.Pose.headRotation = rig.Pose.left.rotation = rig.Pose.right.rotation = Quaternion.identity;
            rig.Avatar = MonkeyAvatar.Create("LocalAvatar", true);
            return rig;
        }

        public void Teleport(Vector3 headWorld, float yaw)
        {
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            transform.position += headWorld - HeadPosition;
            needsReset = true;
        }

        public void SetSpawn(Vector3 position, float kill, float gravity)
        {
            spawn = position;
            killY = kill;
            Locomotion.gravity = gravity;
            Respawn();
        }

        public void Respawn() { Teleport(spawn, 0); }

        public void Tick(float dt)
        {
            Source.Read(ref Pose, dt);
            if (Mathf.Abs(Pose.turn) > 0.001f)
            {
                Vector3 before = HeadPosition;
                transform.RotateAround(before, Vector3.up, Pose.turn);
                TotalTurned += Mathf.Abs(Pose.turn);
                needsReset |= Mathf.Abs(Pose.turn) > 20f;   // snap turns must not drag planted hands
            }
            ApplyCamera();

            targets[0] = transform.TransformPoint(Pose.left.position);
            targets[1] = transform.TransformPoint(Pose.right.position);
            active[0] = Pose.left.active; active[1] = Pose.right.active;
            if (LongArms)
            {
                Vector3 h = HeadPosition;
                for (int i = 0; i < 2; i++) targets[i] = h + (targets[i] - h) * 1.8f;
            }
            Locomotion.armLength = LongArms ? 2.2f : 1.15f;
            Locomotion.maxSpeed = (SpeedBoost ? 15f : 8f) * SpeedScale;
            Locomotion.jumpBoost = (SpeedBoost ? 1.8f : 1.18f) * SpeedScale;
            grip[0] = Pose.left.grip; grip[1] = Pose.right.grip;

            if (needsReset)
            {
                var v = Locomotion.velocity;
                bool turned = Mathf.Abs(Pose.turn) > 20f;
                Locomotion.Reset(targets[0], targets[1]);
                if (turned) Locomotion.velocity = Quaternion.Euler(0, Pose.turn, 0) * v;
                needsReset = false;
            }

            if (Frozen)
            {
                Locomotion.velocity = Vector3.zero;
                Locomotion.hands[0].position = targets[0];
                Locomotion.hands[1].position = targets[1];
            }
            else if (Fly || NoClip)
            {
                Vector3 flight = Pose.thrust ? HeadRotation * Vector3.forward * (SpeedBoost ? 12f : 5f) : Vector3.zero;
                Locomotion.Fly(transform, HeadPosition, flight, NoClip, dt);
                for (int i = 0; i < 2; i++) Locomotion.hands[i].position = targets[i] + flight * dt;
            }
            else Locomotion.Step(transform, HeadPosition, targets, active, grip, dt);

            for (int i = 0; i < 2; i++)
            {
                bool touching = Locomotion.hands[i].touching;
                if (touching && !wasTouching[i])
                    Source.Haptic(i, Mathf.Clamp01(0.15f + Locomotion.velocity.magnitude * 0.08f));
                wasTouching[i] = touching;
                Source.SetContact(i, touching);
            }

            if (!NoClip && ((Locomotion.HitHazard && !GodMode) || HeadPosition.y < killY)) Respawn();

            Avatar.SetPose(HeadPosition, HeadRotation, HandPosition(0), HandRotation(0), HandPosition(1), HandRotation(1));
        }

        void ApplyCamera()
        {
            Cam.transform.localPosition = Pose.headPosition;
            Cam.transform.localRotation = Pose.headRotation;
        }
    }
}
