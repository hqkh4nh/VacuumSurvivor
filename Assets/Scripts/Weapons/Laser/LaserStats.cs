using UnityEngine;

namespace VacuumSurvivor
{
    // Một lượt LIDAR có sát thương theo giây, thời gian chờ, số tia và tầm quét.
    public struct LaserTuning
    {
        public float Damage;
        public float Cycle;
        public int Beams;
        public float Range;
    }

    /// Tầm được truyền trực tiếp. Ba mảng còn lại tính chỉ số từ cấp 1 và dùng phần tử cuối khi vượt cấp.
    public static class LaserStats
    {
        public static LaserTuning For(float[] damage, float[] cycle, int[] beams, float range, int level)
        {
            return new LaserTuning
            {
                Damage = damage[Clamp(level, damage.Length)],
                Cycle = cycle[Clamp(level, cycle.Length)],
                Beams = beams[Clamp(level, beams.Length)],
                Range = range,
            };
        }

        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
