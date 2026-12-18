using UnityEngine;

namespace VacuumSurvivor
{
    // Thông số chổi gồm số chổi, sát thương mỗi giây, khoảng cách đến tâm và tốc độ quay.
    public struct OrbitTuning
    {
        public int Count;
        public float Dps;
        public float Radius;
        public float RotSpeed;
    }

    /// Tra từng mảng theo cấp trừ 1. Cấp vượt bảng dùng giá trị cuối của chính mảng đó.
    public static class OrbitStats
    {
        public static OrbitTuning For(int[] count, float[] dps, float[] radius, float[] rotSpeed, int level)
        {
            return new OrbitTuning
            {
                Count = count[Clamp(level, count.Length)],
                Dps = dps[Clamp(level, dps.Length)],
                Radius = radius[Clamp(level, radius.Length)],
                RotSpeed = rotSpeed[Clamp(level, rotSpeed.Length)],
            };
        }

        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
