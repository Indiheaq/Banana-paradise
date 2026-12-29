using UnityEngine;

namespace Branchbound
{
    /// <summary>Special behaviour for a piece of level geometry.</summary>
    public class Surface : MonoBehaviour
    {
        public float slip;     // 0 = grippy, 1 = ice
        public float bounce;   // launch speed along the normal when touched
        public bool hazard;    // touching it respawns you
    }
}
