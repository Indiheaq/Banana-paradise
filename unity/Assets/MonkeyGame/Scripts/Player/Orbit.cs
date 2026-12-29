using UnityEngine;

namespace Branchbound
{
    /// <summary>Spins the stars of an aura around the body.</summary>
    public class Orbit : MonoBehaviour
    {
        void Update() { transform.localRotation = Quaternion.Euler(0, Time.time * 60f, 0); }
    }
}
