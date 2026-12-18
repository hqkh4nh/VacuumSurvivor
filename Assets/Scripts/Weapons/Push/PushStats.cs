using UnityEngine;

namespace VacuumSurvivor
{
    // Còi có sát thương mỗi lần phát, lực đẩy, thời gian giữa hai lần và bán kính tác dụng.
    public struct PushTuning
    {
        public float Damage;
        public float Knockback;
        public float Cycle;
        public float Radius;
    }

    /// Chuyển cấp bắt đầu từ 1 thành chỉ số từ 0. Giới hạn riêng cho từng bảng thông số.
    public static class PushStats
    {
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

        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
