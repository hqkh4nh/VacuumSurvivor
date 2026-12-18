using UnityEngine;

namespace VacuumSurvivor
{
    // Thông số một loạt đạn nước gồm sát thương mỗi viên, thời gian hồi, số viên, tầm và tốc độ bay.
    public struct ProjectileTuning
    {
        public float Damage;
        public float Cooldown;
        public int Shots;
        public float Range;
        public float Speed;
    }

    /// Tốc độ dùng chung cho các cấp. Các mảng còn lại dùng chỉ số cấp trừ 1 và giới hạn trong từng mảng.
    public static class ProjectileStats
    {
        public static ProjectileTuning For(float[] damage, float[] cooldown, int[] shots, float[] range, float speed, int level)
        {
            return new ProjectileTuning
            {
                Damage = damage[Clamp(level, damage.Length)],
                Cooldown = cooldown[Clamp(level, cooldown.Length)],
                Shots = shots[Clamp(level, shots.Length)],
                Range = range[Clamp(level, range.Length)],
                Speed = speed,
            };
        }

        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
