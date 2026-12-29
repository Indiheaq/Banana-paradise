using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRDevices = UnityEngine.XR.InputDevices;
using XRUsages = UnityEngine.XR.CommonUsages;

namespace Branchbound
{
    public struct HandInput
    {
        public Vector3 position;     // tracking space
        public Quaternion rotation;
        public bool active;          // false = hand is resting and cannot push
        public bool grip;
    }

    public struct RigInput
    {
        public Vector3 headPosition;
        public Quaternion headRotation;
        public HandInput left, right;
        public float turn;           // degrees this frame
        public bool menu;            // pressed this frame
        public bool thrust;          // owner fly: move where you look
    }

    public abstract class PlayerInputSource
    {
        public abstract bool IsVR { get; }
        public abstract void Read(ref RigInput input, float dt);
        public virtual void Haptic(int hand, float strength) { }
        /// <summary>Screen taps for UI (phone and desktop).</summary>
        public virtual bool TryGetTap(out Vector2 screen) { screen = default(Vector2); return false; }
        /// <summary>Called when a hand starts touching the world (lets phones turn a held finger into a grab).</summary>
        public virtual void SetContact(int hand, bool touching) { }
    }

    /// <summary>Head and controllers through OpenXR.</summary>
    public class XRInputSource : PlayerInputSource
    {
        bool menuWas, snapReady = true;
        public override bool IsVR { get { return true; } }

        static void Pose(XRNode node, ref Vector3 position, ref Quaternion rotation)
        {
            var d = XRDevices.GetDeviceAtXRNode(node);
            Vector3 p; Quaternion q;
            if (d.TryGetFeatureValue(XRUsages.devicePosition, out p)) position = p;
            if (d.TryGetFeatureValue(XRUsages.deviceRotation, out q)) rotation = q;
        }

        static HandInput Hand(XRNode node, HandInput previous)
        {
            Pose(node, ref previous.position, ref previous.rotation);
            var d = XRDevices.GetDeviceAtXRNode(node);
            bool tracked;
            previous.active = d.isValid && (!d.TryGetFeatureValue(XRUsages.isTracked, out tracked) || tracked);
            bool grip;
            previous.grip = d.TryGetFeatureValue(XRUsages.gripButton, out grip) && grip;
            return previous;
        }

        public override void Read(ref RigInput i, float dt)
        {
            Pose(XRNode.Head, ref i.headPosition, ref i.headRotation);
            i.left = Hand(XRNode.LeftHand, i.left);
            i.right = Hand(XRNode.RightHand, i.right);

            var l = XRDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var r = XRDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool t1, t2;
            i.thrust = (l.TryGetFeatureValue(XRUsages.triggerButton, out t1) && t1) |
                       (r.TryGetFeatureValue(XRUsages.triggerButton, out t2) && t2);
            bool m;
            bool menu = l.TryGetFeatureValue(XRUsages.menuButton, out m) && m;
            bool y;
            menu |= l.TryGetFeatureValue(XRUsages.secondaryButton, out y) && y;
            i.menu = menu && !menuWas;
            menuWas = menu;

            // Right stick only turns. There is deliberately no stick locomotion.
            Vector2 stick;
            r.TryGetFeatureValue(XRUsages.primary2DAxis, out stick);
            i.turn = 0;
            if (SaveData.Current.smoothTurn)
            {
                if (Mathf.Abs(stick.x) > 0.25f) i.turn = stick.x * 110f * dt;
            }
            else
            {
                if (Mathf.Abs(stick.x) > 0.7f && snapReady) { i.turn = Mathf.Sign(stick.x) * 45f; snapReady = false; }
                if (Mathf.Abs(stick.x) < 0.3f) snapReady = true;
            }
        }

        public override void Haptic(int hand, float strength)
        {
            XRDevices.GetDeviceAtXRNode(hand == 0 ? XRNode.LeftHand : XRNode.RightHand).SendHapticImpulse(0, strength, 0.04f);
        }
    }

    /// <summary>
    /// Phone controls. Drag on the lower left/right of the screen to move that arm (swipe down to push off,
    /// swipe up to reach). Hold a finger still while touching a surface to grab it. Drag the upper screen to look.
    /// </summary>
    public class TouchInputSource : PlayerInputSource
    {
        const float LookZone = 0.6f;   // above this fraction of the screen height = look
        const float Gain = 2.6f;

        class Finger
        {
            public int id = -1;
            public Vector2 start, last;
            public float still;
            public bool contact, grab;
        }

        readonly Finger[] hands = { new Finger(), new Finger() };
        int lookId = -1;
        Vector2 lookLast, tap;
        bool hasTap;
        float pitch;

        public override bool IsVR { get { return false; } }

        public override bool TryGetTap(out Vector2 screen)
        {
            screen = tap;
            bool had = hasTap;
            hasTap = false;
            return had;
        }

        public override void SetContact(int hand, bool touching) { hands[hand].contact = touching; }

        /// <summary>Stops a finger that pressed a UI button from also moving an arm.</summary>
        public void CancelTap(Vector2 screen)
        {
            foreach (var f in hands) if (f.id >= 0 && (f.start - screen).sqrMagnitude < 4f) f.id = -1;
        }

        public override void Read(ref RigInput i, float dt)
        {
            i.turn = 0;
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var t in screen.touches)
                {
                    var phase = t.phase.ReadValue();
                    int id = t.touchId.ReadValue();
                    Vector2 p = t.position.ReadValue();
                    if (t.press.wasPressedThisFrame)
                    {
                        tap = p; hasTap = true;
                        if (p.y > Screen.height * LookZone) { lookId = id; lookLast = p; }
                        else
                        {
                            var f = hands[p.x < Screen.width * 0.5f ? 0 : 1];
                            f.id = id; f.start = f.last = p; f.still = 0; f.grab = false;
                        }
                        continue;
                    }
                    bool ended = phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                                 phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                    if (id == lookId)
                    {
                        Vector2 d = (p - lookLast) / Screen.height;
                        lookLast = p;
                        i.turn += d.x * 160f;
                        pitch = Mathf.Clamp(pitch - d.y * 120f, -70f, 70f);
                        if (ended) lookId = -1;
                    }
                    foreach (var f in hands)
                    {
                        if (f.id != id) continue;
                        bool moving = (p - f.last).magnitude > Screen.height * 0.004f;
                        f.still = moving ? 0 : f.still + dt;
                        f.last = p;
                        if (ended) f.id = -1;
                    }
                }
            }

            i.headPosition = new Vector3(0, 1.2f, 0);
            i.headRotation = Quaternion.Euler(pitch, 0, 0);
            i.left = Arm(0, -1, i.headPosition);
            i.right = Arm(1, 1, i.headPosition);
            i.thrust = hands[0].id >= 0 || hands[1].id >= 0;
        }

        HandInput Arm(int index, float side, Vector3 head)
        {
            var f = hands[index];
            var rest = new Vector3(side * 0.32f, -0.42f, 0.42f);
            var h = new HandInput { rotation = Quaternion.identity };
            if (f.id >= 0)
            {
                Vector2 d = (f.last - f.start) / Screen.height * Gain;
                rest += new Vector3(d.x * 0.6f, d.y, d.y * 0.8f);
                h.active = true;
                if (f.still > 0.3f && f.contact) f.grab = true;
                h.grip = f.grab;
            }
            else f.grab = false;
            h.position = head + Vector3.ClampMagnitude(rest, 1.05f);
            return h;
        }
    }

    /// <summary>Editor testing: hold left/right mouse to move an arm; A/D turn; arrows look; Space grabs; Tab menu.</summary>
    public class DesktopInputSource : PlayerInputSource
    {
        readonly Vector2[] offset = new Vector2[2];
        float pitch;
        public override bool IsVR { get { return false; } }

        public override bool TryGetTap(out Vector2 screen)
        {
            var m = Mouse.current;
            screen = m != null ? m.position.ReadValue() : Vector2.zero;
            return m != null && m.leftButton.wasPressedThisFrame;
        }

        public override void Read(ref RigInput i, float dt)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null || m == null) return;
            i.turn = ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0)) * 100f * dt;
            pitch = Mathf.Clamp(pitch + ((k.downArrowKey.isPressed ? 1 : 0) - (k.upArrowKey.isPressed ? 1 : 0)) * 80f * dt, -70, 70);
            i.menu = k.tabKey.wasPressedThisFrame;
            i.headPosition = new Vector3(0, 1.2f, 0);
            i.headRotation = Quaternion.Euler(pitch, 0, 0);
            i.thrust = k.spaceKey.isPressed;
            Vector2 delta = m.delta.ReadValue() / Screen.height * 2.5f;
            i.left = Arm(0, -1, m.leftButton.isPressed, delta, k.spaceKey.isPressed, i.headPosition);
            i.right = Arm(1, 1, m.rightButton.isPressed, delta, k.spaceKey.isPressed, i.headPosition);
        }

        HandInput Arm(int index, float side, bool held, Vector2 delta, bool grip, Vector3 head)
        {
            offset[index] = held ? Vector2.ClampMagnitude(offset[index] + delta, 1f) : Vector2.zero;
            var p = new Vector3(side * 0.32f + offset[index].x * 0.6f, -0.42f + offset[index].y, 0.42f + offset[index].y * 0.8f);
            return new HandInput { position = head + p, rotation = Quaternion.identity, active = held, grip = held && grip };
        }
    }
}
