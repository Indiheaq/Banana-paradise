using UnityEngine;

namespace Branchbound
{
    /// <summary>Swirls the wind round a tilted blade.</summary>
    public class Wind : MonoBehaviour
    {
        public float tilt;

        void Update()
        {
            var blade = Quaternion.Euler(0, 0, tilt) * Vector3.up;
            transform.localRotation = Quaternion.AngleAxis(Time.time * 320f, blade);
        }
    }
}
