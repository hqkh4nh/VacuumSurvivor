using UnityEngine;

namespace VacuumSurvivor
{
    /// Máy hút bụi đỗ trong bếp là vật trang trí. Khi EnemySpawner gọi boss thật, ẩn hình này đi.
    public sealed class SleepingVacuum : MonoBehaviour
    {
        void OnEnable() => GameEvents.BossPhase += Wake;
        void OnDisable() => GameEvents.BossPhase -= Wake;
        void Wake() => gameObject.SetActive(false);
    }
}
