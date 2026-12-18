using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Các phép tính ngắm bắn độc lập với scene. ProjectileWeapon dùng Lead khi mục tiêu có vận tốc.
    public static class Targeting
    {
        /// Ước lượng thời gian bay hai lần. Giới hạn dự đoán ở 0,35 giây vì quái có thể đổi hướng.
        public static Vector2 Lead(Vector2 offset, Vector2 velocity, float speed)
        {
            float seconds = Mathf.Min(0.35f, offset.magnitude / speed);
            Vector2 estimate = offset + velocity * seconds;
            seconds = Mathf.Min(0.35f, estimate.magnitude / speed);
            return offset + velocity * seconds;
        }

        // Trả chỉ số điểm gần gốc nhất, hoặc -1 nếu danh sách rỗng.
        public static int Nearest(Vector2 origin, IReadOnlyList<Vector2> points)
        {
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
