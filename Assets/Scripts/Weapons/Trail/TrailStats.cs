using UnityEngine;

namespace VacuumSurvivor
{
    // Vệt lau có sát thương mỗi giây, khoảng cách thời gian giữa hai lần thả, tuổi thọ và kích thước.
    public struct TrailTuning
    {
        public float Dps;
        public float Interval;
        public float Lifetime;
        public float Width;
    }

    /// Mỗi cấp đọc một phần tử ở từng mảng. Nếu cấp vượt số phần tử thì dùng phần tử cuối.
    public static class TrailStats
    {
        public static TrailTuning For(float[] dps, float[] interval, float[] lifetime, float[] width, int level)
        {
            return new TrailTuning
            {
                Dps = dps[Clamp(level, dps.Length)],
                Interval = interval[Clamp(level, interval.Length)],
                Lifetime = lifetime[Clamp(level, lifetime.Length)],
                Width = width[Clamp(level, width.Length)],
            };
        }

        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
