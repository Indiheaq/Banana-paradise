using UnityEngine;

namespace Branchbound
{
    /// <summary>Bring your arm to your mouth to take a bite. Three bites eat it, and a new one appears later.</summary>
    public class GummyBear : MonoBehaviour
    {
        const float Near = 0.2f, Away = 0.3f, Regrow = 15f;
        public Transform head;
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
