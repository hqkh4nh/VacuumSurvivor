using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Mỗi prefab phòng lưu kích thước sàn và các collider được gán trong Inspector.
    /// Ba bố cục mặc định là LivingRoom 32 × 24,
    /// Bedroom 22 × 18 và Kitchen 34 × 18, tính theo đơn vị trong game.
    /// walls chặn vật ở mép. ClearPosition chỉ cần duyệt obstacles vì RoomBounds đã giới hạn điểm theo sàn.
    /// </summary>
    public sealed class RoomLayout : MonoBehaviour
    {
        [SerializeField] Vector2 size;  // Chiều rộng và chiều cao phần sàn, chưa tính tường.
        [SerializeField] SpriteRenderer floor;  // Hình sàn hiển thị trong thế giới game.
        [SerializeField] BoxCollider2D[] walls;  // Các collider tạo biên vật lý của phòng.
        [SerializeField] BoxCollider2D[] obstacles;  // Các hộp cản bên trong phòng dùng để tìm chỗ trống.

        // Cung cấp thông tin của prefab cho lớp khác đọc, còn việc gán dữ liệu thực hiện ở Inspector.
        public Vector2 Size => size;
        public SpriteRenderer Floor => floor;

        /// <summary>
        /// Tìm tâm mới gần point cho vật có bán kính radius trong vùng sàn area khi phòng vừa đổi bố cục.
        /// </summary>
        public Vector2 ClearPosition(Vector2 point, float radius, Rect area)
        {
            // Nới mỗi hộp cản theo bán kính vật và khoảng hở 0,16. Với robot r = 0,45, padding = 0,61 đơn vị.
            float padding = radius + 0.16f;
            // Hàm cục bộ dùng chung padding và obstacles.
            // bounds là hộp bao song song trục X, Y trong thế giới.
            // So sánh nghiêm ngặt cho phép chọn điểm vừa chạm đúng cạnh hộp đã nới.
            bool Blocked(Vector2 candidate)
            {
                foreach (var obstacle in obstacles)
                {
                    var bounds = obstacle.bounds;
                    if (candidate.x > bounds.min.x - padding && candidate.x < bounds.max.x + padding &&
                        candidate.y > bounds.min.y - padding && candidate.y < bounds.max.y + padding) return true;
                }
                return false;
            }
            // Giữ nguyên vị trí cũ nếu vẫn trống, tránh làm robot nhảy chỗ sau mỗi lần đổi phòng.
            if (!Blocked(point)) return point;
            Vector2 best = area.center;  // Vị trí dự phòng nếu không tìm được ứng viên trống.
            float distance = float.PositiveInfinity;  // Bình phương khoảng cách tốt nhất đã gặp.
            // Consider cập nhật best và distance của hàm ngoài.
            // Kẹp vào sàn trước vì thao tác kẹp có thể đẩy điểm vào món đồ khác.
            void Consider(Vector2 candidate)
            {
                candidate = RoomGeometry.Clamp(area, candidate, Vector2.one * radius);
                // So sánh bình phương cho cùng thứ tự gần xa nhưng không cần tính căn bậc hai.
                float next = (candidate - point).sqrMagnitude;
                if (next >= distance || Blocked(candidate)) return;
                best = candidate;
                distance = next;
            }
            // Thử tâm phòng rồi thử bốn phía của từng vật cản.
            // Hai điểm trái/phải giữ Y gốc, hai điểm trên/dưới giữ X gốc.
            // Kết quả là điểm gần nhất trong tập ứng viên đã thử.
            Consider(area.center);
            foreach (var obstacle in obstacles)
            {
                var bounds = obstacle.bounds;
                Consider(new Vector2(bounds.min.x - padding, point.y));
                Consider(new Vector2(bounds.max.x + padding, point.y));
                Consider(new Vector2(point.x, bounds.min.y - padding));
                Consider(new Vector2(point.x, bounds.max.y + padding));
            }
            return best;
        }
    }
}
