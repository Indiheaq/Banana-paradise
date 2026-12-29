using UnityEngine;

namespace Branchbound
{
    /// <summary>Jagged bolts that jump to a new shape many times a second.</summary>
    public class Lightning : MonoBehaviour
    {
        const int Points = 7;
        LineRenderer[] bolts;
        Vector3 from, to;
        float spread, jitter, next;

        /// <summary>Bolts crackling around a hammer head.</summary>
        public static void Around(Transform parent, Vector3 centre, Color color)
        {
            var go = new GameObject("Lightning");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.AddComponent<Lightning>().Make(color, 8, 0.012f);
            go.GetComponent<Lightning>().spread = 0.3f;
        }

        /// <summary>One big strike from the sky onto a spot.</summary>
        public static void Strike(Vector3 at, Color color)
        {
            var go = new GameObject("Strike");
            var bolt = go.AddComponent<Lightning>();
            bolt.from = at + Vector3.up * 6f;
            bolt.to = at;
            bolt.jitter = 0.35f;
            bolt.Make(color, 3, 0.09f);
            Destroy(go, 0.45f);
        }

        void Make(Color color, int count, float width)
        {
            bolts = new LineRenderer[count];
            for (int i = 0; i < count; i++)
            {
                var child = new GameObject("Bolt");
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = Points;
                line.widthMultiplier = width;
                line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.3f);
                // Every other bolt has a white-hot core colour.
                line.sharedMaterial = World.Mat(i % 2 == 0 ? color : Color.Lerp(color, Color.white, 0.75f), 1.4f);
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bolts[i] = line;
            }
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.06f;
            foreach (var line in bolts)
            {
                Vector3 a = from, b = to;
                if (spread > 0f)   // from the hammer head out into the air
                {
                    a = Vector3.Scale(Random.onUnitSphere, new Vector3(0.17f, 0.1f, 0.1f));
                    b = a + Random.onUnitSphere * spread * Random.Range(0.4f, 1f);
                }
                float shake = spread > 0f ? 0.045f : jitter;
                for (int i = 0; i < Points; i++)
                {
                    Vector3 point = Vector3.Lerp(a, b, i / (Points - 1f));
                    if (i > 0 && i < Points - 1) point += Random.insideUnitSphere * shake;
                    line.SetPosition(i, point);
                }
            }
        }
    }
}
