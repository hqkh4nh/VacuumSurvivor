using UnityEngine;

namespace VacuumSurvivor
{
    // Còi có sát thương mỗi lần phát, lực đẩy, thời gian giữa hai lần và bán kính tác dụng.
    public struct PushTuning
    {
        public float Damage;  // Sát thương một lần khi phát còi.
        public float Knockback;  // Độ lớn xung lực hướng ra ngoài.
        public float Cycle;  // Khoảng thời gian giữa hai lần phát tính bằng giây.
        public float Radius;  // Bán kính ảnh hưởng tính từ robot.
    }

    /// <summary>Chuyển cấp bắt đầu từ 1 thành chỉ số từ 0. Giới hạn riêng cho từng bảng thông số.</summary>
    public static class PushStats
    {
        // Lấy một bộ thông số cùng cấp cho cả sát thương tức thời và hiệu ứng sóng lan ra.
        public static PushTuning For(float[] damage, float[] knockback, float[] cycle, float[] radius, int level)
        {
            return new PushTuning
            {
                Damage = damage[Clamp(level, damage.Length)],
                Knockback = knockback[Clamp(level, knockback.Length)],
                Cycle = cycle[Clamp(level, cycle.Length)],
                Radius = radius[Clamp(level, radius.Length)],
            };
        }

        // Trừ 1 vì cấp đầu dùng vị trí 0. Chặn lại chỉ số nếu cấp cao hơn độ dài của bảng.
        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
