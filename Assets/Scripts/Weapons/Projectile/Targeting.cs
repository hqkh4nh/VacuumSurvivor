using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Các phép tính ngắm bắn độc lập với scene. ProjectileWeapon dùng Lead khi mục tiêu có vận tốc.
    /// </summary>
    public static class Targeting
    {
        /// <summary>
        /// Ước lượng thời gian bay hai lần. Giới hạn dự đoán ở 0,35 giây vì quái có thể đổi hướng.
        /// </summary>
        public static Vector2 Lead(Vector2 offset, Vector2 velocity, float speed)
        {
            // offset là độ lệch tới địch, velocity là vận tốc địch, speed là tốc độ đạn.
            // Quãng đường chia tốc độ cho thời gian bay dự kiến.
            float seconds = Mathf.Min(0.35f, offset.magnitude / speed);
            Vector2 estimate = offset + velocity * seconds;
            seconds = Mathf.Min(0.35f, estimate.magnitude / speed);
            return offset + velocity * seconds;
        }

        // Trả chỉ số điểm gần gốc nhất, hoặc -1 nếu danh sách rỗng.
        public static int Nearest(Vector2 origin, IReadOnlyList<Vector2> points)
        {
            // best lưu chỉ số, bestSq lưu bình phương khoảng cách.
            // So sánh bình phương giữ nguyên thứ tự gần xa.
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                float sq = (points[i] - origin).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }
    }
}
