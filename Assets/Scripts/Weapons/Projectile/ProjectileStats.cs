using UnityEngine;

namespace VacuumSurvivor
{
    // Thông số một loạt đạn nước gồm sát thương mỗi viên, thời gian hồi, số viên, tầm và tốc độ bay.
    public struct ProjectileTuning
    {
        public float Damage;  // Sát thương của từng giọt nước.
        public float Cooldown;  // Thời gian chờ giữa hai loạt, tính bằng giây.
        public int Shots;  // Số viên trong cùng một loạt.
        public float Range;  // Tầm tìm mục tiêu và quãng bay tối đa của đạn.
        public float Speed;  // Vận tốc bay theo đơn vị thế giới mỗi giây.
    }

    /// <summary>
    /// Tốc độ dùng chung cho các cấp. Các mảng còn lại dùng chỉ số cấp trừ 1 và giới hạn trong từng mảng.
    /// </summary>
    public static class ProjectileStats
    {
        // Tra thông số theo cấp trước khi ngắm. Speed được dùng cả để dự đoán vị trí mục tiêu và phóng đạn.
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

        // Đổi cấp thành chỉ số mảng. Nếu đã vượt số phần tử thì dùng giá trị cuối của bảng đang tra.
        static int Clamp(int level, int length) => Mathf.Clamp(level - 1, 0, length - 1);
    }
}
