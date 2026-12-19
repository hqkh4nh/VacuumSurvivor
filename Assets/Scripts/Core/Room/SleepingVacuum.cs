using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Hình máy hút bụi đang đỗ trong bếp chỉ dùng để trang trí.
    /// Đến pha boss, ẩn hình này để tránh vẽ hai máy cùng lúc.
    /// </summary>
    public sealed class SleepingVacuum : MonoBehaviour
    {
        // Chỉ nghe BossPhase khi phòng bếp và đối tượng trang trí đang bật.
        // Dấu += đăng ký hàm, -= hủy đúng hàm đó.
        void OnEnable() => GameEvents.BossPhase += Wake;
        void OnDisable() => GameEvents.BossPhase -= Wake;
        // SetActive(false) tắt cả đối tượng trang trí, đồng thời khiến Unity gọi OnDisable để gỡ đăng ký.
        void Wake() => gameObject.SetActive(false);
    }
}
