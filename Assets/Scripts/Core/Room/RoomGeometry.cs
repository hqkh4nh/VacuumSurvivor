using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Các phép tính dùng chung cho tâm robot, khung camera và vị trí sinh quái.
    /// Có thể gọi trực tiếp trong EditMode.
    /// </summary>
    public static class RoomGeometry
    {
        /// <summary>
        /// Kẹp tâm position vào hình chữ nhật room. halfSize là khoảng từ tâm tới mép vật theo X và Y,
        /// ví dụ robot dùng (r, r), còn camera dùng nửa chiều rộng và nửa chiều cao khung nhìn.
        /// </summary>
        public static Vector2 Clamp(Rect room, Vector2 position, Vector2 halfSize)
        {
            return new Vector2(
                ClampAxis(position.x, room.xMin, room.xMax, halfSize.x),
                ClampAxis(position.y, room.yMin, room.yMax, halfSize.y));
        }

        // Trên một trục, min và max là hai mép phòng. margin là khoảng dành cho nửa kích thước của vật.
        // Ví dụ mép X ở ±16, robot bán kính 0,45 thì tâm chỉ được trong đoạn từ -15,55 đến 15,55.
        static float ClampAxis(float value, float min, float max, float margin)
        {
            margin = Mathf.Max(0f, margin);
            // Nếu vật bằng hoặc rộng hơn phòng, hai cận có thể trùng hoặc đảo thứ tự.
            // Đặt tâm vào giữa trục đó.
            return margin * 2f >= max - min ? (min + max) * 0.5f : Mathf.Clamp(value, min + margin, max - margin);
        }

        /// <summary>
        /// Tìm điểm sinh quái quanh player trong room, ưu tiên ngoài khung camera view. distance là khoảng cách
        /// mong muốn, radius là bán kính quái và angle là góc bắt đầu tính bằng độ.
        /// </summary>
        public static Vector2 Spawn(Rect room, Vector2 player, Rect view, float radius, float distance, float angle)
        {
            // Nới khung nhìn thêm bán kính và 0,25 đơn vị.
            // Kiểm tra tâm quái với khung đã nới để mép hình không vừa ló ra.
            float padding = radius + 0.25f;
            Rect visible = Rect.MinMaxRect(view.xMin - padding, view.yMin - padding, view.xMax + padding, view.yMax + padding);
            Vector2 margin = Vector2.one * radius;  // Khoảng cách từ tâm quái đến mép sàn.
            // minDistance là khoảng cách sàng lọc khi tìm điểm khuất. Nếu yêu cầu 8 thì giữ ít nhất 3,
            // còn nếu yêu cầu 2 thì chỉ cần 2. Điểm dự phòng xa nhất được xét riêng.
            float minDistance = Mathf.Min(3f, distance);
            // Thử đều một vòng với bước 360/32 = 11,25 độ.
            // Sin và Cos nhận radian, nên đổi đơn vị trước khi tính.
            for (int i = 0; i < 32; i++)
            {
                float a = (angle + i * 360f / 32f) * Mathf.Deg2Rad;
                // Kẹp về phía trong tường có thể đẩy điểm sinh trở lại màn hình hoặc quá gần robot.
                // Xét cả hai điều kiện sau khi kẹp.
                Vector2 candidate = Clamp(room, player + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * distance, margin);
                if (!visible.Contains(candidate) && Vector2.Distance(candidate, player) >= minDistance) return candidate;
            }

            // Nếu không có điểm phù hợp trên vòng,
            // thử sát ngoài bốn cạnh vùng nhìn đã nới rồi thử bốn góc phòng.
            // Độ lệch 0,01 giúp tránh đặt ứng viên đúng trên ranh giới khi gọi Contains.
            var candidates = new[]
            {
                new Vector2(player.x, visible.yMin - 0.01f), new Vector2(player.x, visible.yMax + 0.01f),
                new Vector2(visible.xMin - 0.01f, player.y), new Vector2(visible.xMax + 0.01f, player.y),
                new Vector2(room.xMin, room.yMin), new Vector2(room.xMax, room.yMin),
                new Vector2(room.xMin, room.yMax), new Vector2(room.xMax, room.yMax),
            };
            // nearestHidden giữ điểm khuất gần nhất đủ xa robot.
            // farthest giữ điểm xa nhất kể cả khi còn trong tầm nhìn.
            Vector2 nearestHidden = Vector2.zero;
            Vector2 farthest = Clamp(room, player, margin);
            // Mọi khoảng cách hợp lệ đều nhỏ hơn vô cùng và lớn hơn -1,
            // nên ứng viên đầu có thể thay các mốc ban đầu.
            float nearestDistance = float.PositiveInfinity;
            float farthestDistance = -1f;
            foreach (var point in candidates)
            {
                Vector2 candidate = Clamp(room, point, margin);
                float d = Vector2.Distance(player, candidate);  // Khoảng cách thực sau khi ép vào biên.
                if (d > farthestDistance) { farthestDistance = d; farthest = candidate; }
                if (!visible.Contains(candidate) && d >= minDistance && d < nearestDistance)
                { nearestDistance = d; nearestHidden = candidate; }
            }
            // nearestDistance còn vô cùng nghĩa là chưa tìm được
            // điểm khuất hợp lệ, thường vì camera thấy cả phòng.
            return float.IsPositiveInfinity(nearestDistance) ? farthest : nearestHidden;
        }
    }
}
