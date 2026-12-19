using UnityEngine;

namespace VacuumSurvivor
{
    // Thông số chổi gồm số chổi, sát thương mỗi giây, khoảng cách đến tâm và tốc độ quay.
    public struct OrbitTuning
    {
        public int Count;  // Số chổi cùng hoạt động.
        public float Dps;  // Sát thương mỗi giây trên mỗi đầu chổi.
        public float Radius;  // Khoảng cách từ robot tới tâm đầu chổi.
        public float RotSpeed;  // Tốc độ quay tính bằng độ mỗi giây.
    }

    /// <summary>Tra từng mảng theo cấp trừ 1. Cấp vượt bảng dùng giá trị cuối của chính mảng đó.</summary>
    public static class OrbitStats
    {
        // Lấy đồng thời bốn thông số để bố trí chổi và tính sát thương theo đúng cấp đang có.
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

        // Cấp trong game bắt đầu từ 1. Giới hạn chỉ số vào từng bảng vì số phần tử có thể khác nhau.
        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
