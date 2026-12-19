using UnityEngine;

namespace VacuumSurvivor
{
    // Vệt lau có sát thương mỗi giây, khoảng cách thời gian giữa hai lần thả, tuổi thọ và kích thước.
    public struct TrailTuning
    {
        public float Dps;  // Sát thương mỗi giây khi đứng trong một vệt.
        public float Interval;  // Số giây chờ giữa hai lần thả nước.
        public float Lifetime;  // Thời gian tồn tại của mỗi vệt theo giây.
        public float Width;  // Giá trị truyền làm bán kính cho TrailPatch.
    }

    /// <summary>Mỗi cấp đọc một phần tử ở từng mảng. Nếu cấp vượt số phần tử thì dùng phần tử cuối.</summary>
    public static class TrailStats
    {
        // Đọc theo cấp lúc thả. Vệt đã có trên sàn giữ nguyên thông số được truyền lúc tạo.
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

        // Chuyển cấp sang chỉ số mảng hợp lệ, kể cả khi mỗi bảng chỉ có một phần dữ liệu cấp.
        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
