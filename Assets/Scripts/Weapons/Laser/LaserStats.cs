using UnityEngine;

namespace VacuumSurvivor
{
    // Một lượt LIDAR có sát thương theo giây, thời gian chờ, số tia và tầm quét.
    public struct LaserTuning
    {
        public float Damage;  // Sát thương mỗi giây khi mục tiêu ở trong tia.
        public float Cycle;  // Số giây chờ sau khi kết thúc một lượt quét.
        public int Beams;  // Số tia được chia đều quanh tâm.
        public float Range;  // Độ dài mỗi tia, cũng là bán kính tìm địch.
    }

    /// <summary>
    /// Tầm được truyền trực tiếp. Ba mảng còn lại tính chỉ số từ cấp 1 và dùng phần tử cuối khi vượt cấp.
    /// </summary>
    public static class LaserStats
    {
        // Chốt thông số một lượt ở cấp level để vẽ và kiểm tra va chạm dùng cùng số tia và tầm.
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

        // Chỉ số hợp lệ của mỗi bảng có dữ liệu nằm từ 0 tới length − 1. Ví dụ cấp 3 đọc phần tử 2.
        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
