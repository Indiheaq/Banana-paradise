using UnityEngine;

namespace Branchbound
{
    /// <summary>
    /// Lies on your left forearm, looking up, wherever the arm goes. Bring it to your mouth to take a bite.
    /// Three bites eat it, and a new one appears later.
    /// </summary>
    public class GummyBear : MonoBehaviour
    {
        const float Near = 0.2f, Away = 0.3f, Regrow = 15f;
        public Transform head, arm;   // arm is the forearm: its "up" points from the elbow to the wrist

        /// <summary>Called by the monkey straight after it poses its arms, so the bear never lags behind.</summary>
        public void Follow(Vector3 handUp, float size)
        {
            if (arm == null) return;
            Vector3 along = arm.up;
            // The side of the forearm that faces the sky. With the arm straight up or down, use the back of the hand.
            Vector3 sky = Vector3.ProjectOnPlane(Vector3.up, along);
            if (sky.sqrMagnitude < 0.04f) sky = Vector3.ProjectOnPlane(handUp, along);
            sky.Normalize();
            Vector3 wrist = arm.position + along * arm.lossyScale.y;
            transform.SetPositionAndRotation(wrist - along * 0.085f * size + sky * 0.062f * size,
                Quaternion.LookRotation(sky, along));   // face to the sky, head towards your hand
        }
        int bites;
        bool ready = true;
        float back;

        void Update()
        {
            if (bites >= 3)
            {
                if (Time.time < back) return;
                bites = 0;
                Show();
            }
            if (head == null) return;
            var mouth = head.TransformPoint(new Vector3(0, -0.08f, 0.17f));
            float far = Vector3.Distance(mouth, transform.position);
            if (far > Away) ready = true;
            else if (ready && far < Near)
            {
                ready = false;   // move your arm away before the next bite
                bites++;
                if (bites == 3) back = Time.time + Regrow;
                Show();
            }
        }

        // The head goes first, then the middle, then the rest.
        void Show()
        {
            foreach (Transform part in transform)
                part.gameObject.SetActive(bites == 0 || (bites == 1 && part.localPosition.y < 0.03f) || (bites == 2 && part.localPosition.y < -0.02f));
        }
    }
}
