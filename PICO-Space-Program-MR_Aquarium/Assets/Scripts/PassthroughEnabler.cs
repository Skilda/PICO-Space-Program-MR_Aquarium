using UnityEngine;
using ByteDance.PICO.XR;

namespace CupToss
{
    /// <summary>
    /// Enables video see-through (passthrough) on PICO OS 6 so the real environment
    /// stays visible behind the game. Safe no-op if the runtime reports failure.
    /// </summary>
    public class PassthroughEnabler : MonoBehaviour
    {
        private void Start()
        {
            try
            {
                PXR_Manager.EnableVideoSeeThrough = true;
                Debug.Log("[CupToss] Video see-through (passthrough) enabled.");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[CupToss] Could not enable passthrough: " + e.Message);
            }
        }
    }
}
