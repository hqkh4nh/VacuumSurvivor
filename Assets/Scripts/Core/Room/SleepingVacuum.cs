using UnityEngine;

namespace VacuumSurvivor
{
    /// The parked vacuum is scenery until the real boss enters the kitchen.
    public sealed class SleepingVacuum : MonoBehaviour
    {
        void OnEnable() => GameEvents.BossPhase += Wake;
        void OnDisable() => GameEvents.BossPhase -= Wake;
        void Wake() => gameObject.SetActive(false);
    }
}
