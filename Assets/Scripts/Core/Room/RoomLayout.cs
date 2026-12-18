using UnityEngine;

namespace VacuumSurvivor
{
    /// Mỗi prefab phòng chứa sàn, tường và collider của nội thất. Sửa cách bố trí ngay trong prefab.
    public sealed class RoomLayout : MonoBehaviour
    {
        [SerializeField] Vector2 size;
        [SerializeField] SpriteRenderer floor;
        [SerializeField] BoxCollider2D[] walls;
        [SerializeField] BoxCollider2D[] obstacles;

        public Vector2 Size => size;
        public SpriteRenderer Floor => floor;

        public Vector2 ClearPosition(Vector2 point, float radius, Rect area)
        {
            // Nới hộp bao mỗi món đồ thêm bán kính vật và khoảng hở 0,16 để chỉ cần kiểm tra tâm.
            float padding = radius + 0.16f;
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
            Vector2 best = area.center;
            float distance = float.PositiveInfinity;
            // So khoảng cách bình phương để khỏi lấy căn. Loại cả điểm bị kẹt sau khi ép vào biên.
            void Consider(Vector2 candidate)
            {
                candidate = RoomGeometry.Clamp(area, candidate, Vector2.one * radius);
                float next = (candidate - point).sqrMagnitude;
                if (next >= distance || Blocked(candidate)) return;
                best = candidate;
                distance = next;
            }
            // Thử tâm phòng và bốn vị trí sát từng món đồ. Nếu không có điểm hợp lệ thì best vẫn là tâm.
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
