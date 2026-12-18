using UnityEngine;

namespace VacuumSurvivor
{
    // Kết quả cho một cấp hút gồm sát thương mỗi giây (DPS) và bán kính tác dụng.
    public struct SuctionTuning
    {
        public float Dps;
        public float Radius;
    }

    /// Cấp 1 đọc phần tử 0. Chặn chỉ số riêng cho từng mảng vì chúng có thể khác độ dài.
    public static class SuctionStats
    {
        public static SuctionTuning For(float[] dps, float[] radius, int level, float overdrive)
        {
            int di = Mathf.Clamp(level - 1, 0, dps.Length - 1);
            int ri = Mathf.Clamp(level - 1, 0, radius.Length - 1);
            // Overdrive từ đế sạc nhân cả hai thông số. Hệ số 2 làm bán kính gấp đôi và diện tích tròn gấp bốn.
            return new SuctionTuning { Dps = dps[di] * overdrive, Radius = radius[ri] * overdrive };
        }
    }
}
