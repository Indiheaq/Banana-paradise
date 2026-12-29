using UnityEngine;

namespace Branchbound
{
    /// <summary>
    /// Arm-driven movement. A hand that meets a surface plants there; because the real hand keeps moving,
    /// the body is moved by the opposite amount. Letting go keeps the recent velocity as momentum.
    /// </summary>
    public class ArmLocomotion
    {
        public class Hand
        {
            public Vector3 position, anchor, normal;
            public bool touching, grabbing;
            public Surface surface;
        }

        // Tuning
        public float gravity = 9.81f;
        public float handRadius = 0.08f;
        public float bodyRadius = 0.2f;
        public float bodyHeight = 0.45f;     // head centre to lower body centre
        public float armLength = 1.15f;
        public float jumpBoost = 1.18f;
        public float maxSpeed = 8f;
        public float wallSlide = 0.6f;
        public float bounciness = 0.45f;

        public readonly Hand[] hands = { new Hand(), new Hand() };
        public Vector3 velocity;
        public bool HitHazard { get; private set; }

        const float Skin = 0.005f;
        const int History = 7;
        readonly Vector3[] history = new Vector3[History];
        int historyCount, historyIndex;
        bool wasSupported;
        static readonly Collider[] overlaps = new Collider[16];

        public void Reset(Vector3 left, Vector3 right)
        {
            velocity = Vector3.zero;
            historyCount = 0;
            wasSupported = false;
            HitHazard = false;
            hands[0].position = left;
            hands[1].position = right;
            foreach (var h in hands) { h.touching = h.grabbing = false; }
        }

        /// <summary>Advances one frame and moves the rig. Hand targets are world positions before moving.</summary>
        public void Step(Transform rig, Vector3 head, Vector3[] targets, bool[] active, bool[] grip, float dt)
        {
            HitHazard = false;
            bool launched = false;
            Vector3 push = Vector3.zero;
            int supports = 0;

            for (int i = 0; i < 2; i++)
            {
                var h = hands[i];
                Vector3 target = head + Vector3.ClampMagnitude(targets[i] - head, armLength);
                if (!active[i]) { h.touching = h.grabbing = false; h.position = target; continue; }

                if (h.touching)
                {
                    if (h.grabbing && !grip[i]) h.grabbing = false;
                    float away = Vector3.Distance(target, h.anchor);
                    bool lifted = !h.grabbing && Vector3.Dot(target - h.anchor, h.normal) > 0.02f;
                    if (lifted || away > (h.grabbing ? 1.3f : 0.9f)) h.touching = h.grabbing = false;
                    if (!h.touching) h.position = h.anchor;
                }

                if (!h.touching) launched |= TryPlant(h, head, target, grip[i]);

                if (!h.touching) { h.position = target; continue; }

                if (grip[i]) h.grabbing = true;
                if (!h.grabbing)
                {
                    float slip = h.surface != null ? h.surface.slip : 0f;
                    if (h.normal.y < 0.5f)
                        h.anchor += Vector3.ProjectOnPlane(Vector3.down, h.normal) * ((wallSlide + slip * 3f) * dt);
                    else if (slip > 0f)
                        h.anchor += Vector3.ProjectOnPlane(velocity, h.normal) * (slip * dt);
                }
                h.position = h.anchor;

                Vector3 d = h.anchor - target;
                // A planted (not grabbing) hand can push you away from a surface but never suck you back in.
                float into = Vector3.Dot(d, h.normal);
                if (!h.grabbing && into < 0f) d -= h.normal * into;
                push += d;
                supports++;
            }

            if (launched)
            {
                foreach (var h in hands) h.touching = h.grabbing = false;
                supports = 0;
                wasSupported = false;
            }

            if (supports > 0)
            {
                push = Vector3.ClampMagnitude(push / supports, maxSpeed * 1.5f * dt);
                Vector3 moved = Move(rig, head, push, false, dt);
                velocity = moved / dt;
                history[historyIndex] = velocity;
                historyIndex = (historyIndex + 1) % History;
                historyCount = Mathf.Min(historyCount + 1, History);
                wasSupported = true;
                return;
            }

            if (wasSupported)   // just let go: turn the recent push into momentum
            {
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < historyCount; i++) sum += history[i];
                velocity = historyCount > 0 ? sum / historyCount : Vector3.zero;
                if (velocity.magnitude > 0.6f) velocity *= jumpBoost;
                historyCount = 0;
                wasSupported = false;
            }

            velocity.y -= gravity * dt;
            velocity = Vector3.ClampMagnitude(velocity, maxSpeed * 1.6f);
            Vector3 horizontal = new Vector3(velocity.x, 0, velocity.z);
            if (horizontal.magnitude > maxSpeed)
            {
                horizontal = horizontal.normalized * maxSpeed;
                velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
            }
            Move(rig, head, velocity * dt, true, dt);
        }

        /// <summary>Owner flight. With noclip nothing blocks you.</summary>
        public void Fly(Transform rig, Vector3 head, Vector3 flight, bool noclip, float dt)
        {
            HitHazard = false;
            velocity = flight;
            historyCount = 0;
            wasSupported = false;
            foreach (var h in hands) h.touching = h.grabbing = false;
            if (noclip) rig.position += flight * dt;
            else Move(rig, head, flight * dt, false, dt);
        }

        /// <summary>Returns true if a bounce pad launched the player.</summary>
        bool TryPlant(Hand h, Vector3 head, Vector3 target, bool grip)
        {
            Vector3 from = h.position;
            if (Physics.Linecast(head, from, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) from = head;
            Vector3 move = target - from;
            float length = move.magnitude;
            RaycastHit hit;
            if (length > 0.0001f && Physics.SphereCast(from, handRadius, move / length, out hit, length + Skin,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                h.touching = true;
                h.anchor = from + move / length * Mathf.Max(0, hit.distance - Skin);
                h.normal = hit.normal;
                h.surface = hit.collider.GetComponent<Surface>();
            }
            else if (grip)   // closing your grip right next to something catches it
            {
                if (Physics.OverlapSphereNonAlloc(target, handRadius + 0.07f, overlaps,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) == 0) return false;
                Vector3 n = target - overlaps[0].ClosestPoint(target);
                h.touching = h.grabbing = true;
                h.anchor = target;
                h.normal = n.sqrMagnitude > 0.00001f ? n.normalized : Vector3.up;
                h.surface = overlaps[0].GetComponent<Surface>();
            }
            if (!h.touching || h.surface == null) return false;
            if (h.surface.hazard) { HitHazard = true; return false; }
            if (h.surface.bounce <= 0f) return false;
            velocity = Vector3.ProjectOnPlane(velocity, h.normal) + h.normal * h.surface.bounce;
            return true;
        }

        /// <summary>Collide-and-slide of the head/body capsule. Airborne hits bounce or slide.</summary>
        Vector3 Move(Transform rig, Vector3 head, Vector3 delta, bool airborne, float dt)
        {
            Vector3 start = head;
            Vector3 down = Vector3.down * bodyHeight;
            for (int i = 0; i < 4 && delta.sqrMagnitude > 1e-8f; i++)
            {
                float length = delta.magnitude;
                Vector3 dir = delta / length;
                RaycastHit hit;
                if (!Physics.CapsuleCast(head, head + down, bodyRadius, dir, out hit, length + Skin,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    head += delta;
                    break;
                }
                float travel = Mathf.Max(0, hit.distance - Skin);
                head += dir * travel;
                delta = Vector3.ProjectOnPlane(dir * (length - travel), hit.normal);

                var surface = hit.collider.GetComponent<Surface>();
                if (surface != null && surface.hazard) HitHazard = true;
                if (!airborne) continue;

                float into = Vector3.Dot(velocity, hit.normal);
                if (surface != null && surface.bounce > 0f)
                {
                    velocity += hit.normal * (surface.bounce - into);
                    break;
                }
                if (into < -4.5f)
                {
                    velocity -= (1f + bounciness) * into * hit.normal;
                    break;
                }
                if (into < 0f) velocity -= into * hit.normal;
                float slip = surface != null ? surface.slip : 0f;
                if (hit.normal.y > 0.7f) velocity *= Mathf.Exp(-Mathf.Lerp(7f, 0.3f, slip) * dt);
            }
            head += Depenetrate(head) + Depenetrate(head + down);
            Vector3 moved = head - start;
            rig.position += moved;
            return moved;
        }

        // All level colliders are boxes, spheres or convex hulls, so ClosestPoint works on every one.
        Vector3 Depenetrate(Vector3 centre)
        {
            Vector3 push = Vector3.zero;
            int n = Physics.OverlapSphereNonAlloc(centre, bodyRadius - 0.01f, overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Vector3 away = centre + push - overlaps[i].ClosestPoint(centre + push);
                float d = away.magnitude;
                if (d < 0.0001f) push += Vector3.up * 0.05f;
                else if (d < bodyRadius) push += away / d * (bodyRadius - d);
            }
            return push;
        }
    }
}
