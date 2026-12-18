using UnityEngine;

namespace VacuumSurvivor
{
    /// Quản lý biên phòng đang chơi. RoomLayout giữ nội thất từng phòng, RoomGeometry tính tọa độ.
    public class RoomBounds : MonoBehaviour
    {
        public static RoomBounds Instance { get; private set; }

        [SerializeField] Vector2 size = new Vector2(32f, 24f);
        [SerializeField] float wallThickness = 0.5f;
        [SerializeField] RoomLayout[] layouts;
        [SerializeField] int selectedLayout;

        public RoomLayout ActiveLayout => layouts != null && layouts.Length > 0 ? layouts[selectedLayout] : null;
        public Vector2 Size => ActiveLayout != null ? ActiveLayout.Size : size;

        // Bật đúng một layout có sẵn trong scene. Clamp chỉ số để không vượt mảng khi chọn phòng.
        public void SelectLayout(int index)
        {
            if (layouts == null || layouts.Length == 0) return;
            selectedLayout = Mathf.Clamp(index, 0, layouts.Length - 1);
            for (int i = 0; i < layouts.Length; i++) layouts[i].gameObject.SetActive(i == selectedLayout);
            // Cập nhật collider ngay để ClearPosition đọc đúng vị trí trong cùng khung hình.
            Physics2D.SyncTransforms();
        }

        // Đổi kích thước cục bộ sang đơn vị thế giới, kể cả khi đối tượng cha bị lật.
        Vector2 Scale => new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        // Area là vùng di chuyển. Tọa độ góc dưới trái bằng tâm trừ nửa kích thước.
        public Rect Area => new Rect((Vector2)transform.position - Vector2.Scale(Size, Scale) * 0.5f, Vector2.Scale(Size, Scale));
        // Camera được nhìn cả hai bức tường đối diện nên mỗi chiều cộng hai lần độ dày tường.
        public Rect OuterArea
        {
            get
            {
                Vector2 outerSize = Vector2.Scale(Size + Vector2.one * (wallThickness * 2f), Scale);
                return new Rect((Vector2)transform.position - outerSize * 0.5f, outerSize);
            }
        }

        void Awake() { Instance = this; SelectLayout(0); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public Vector2 Clamp(Vector2 point, float radius = 0f) => RoomGeometry.Clamp(Area, point, Vector2.one * radius);

        // Giới hạn theo mép sàn trước, sau đó nhờ layout tìm điểm tránh nội thất.
        public Vector2 ClearPosition(Vector2 point, float radius = 0f)
        {
            var position = Clamp(point, radius);
            return ActiveLayout != null ? ActiveLayout.ClearPosition(position, radius, Area) : position;
        }

        // Lấy trục co giãn lớn hơn cho collider tròn. Ví dụ bán kính 0,6 và scale 2,5 chiếm 1,5 đơn vị.
        public static float RadiusOf(GameObject body)
        {
            var circle = body.GetComponent<CircleCollider2D>();
            if (circle == null) return 0f;
            var scale = body.transform.lossyScale;
            return circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        }

        /// Sửa vị trí nếu vừa dịch chuyển ra ngoài, rồi giới hạn cả bước vật lý sắp tới.
        public void Constrain(Rigidbody2D body)
        {
            float radius = RadiusOf(body.gameObject);
            Vector2 position = Clamp(body.position, radius);
            Vector2 velocity = body.linearVelocity;
            // Dự đoán vị trí sau một bước bằng vị trí hiện tại cộng vận tốc nhân thời gian.
            Vector2 requested = position + velocity * Time.fixedDeltaTime;
            Vector2 next = Clamp(requested, radius);
            if (body.position != position) body.position = position;
            // Chỉ sửa trục vượt biên. Chạm tường bên phải vẫn có thể đi dọc tường theo trục Y.
            if (next.x != requested.x) velocity.x = (next.x - position.x) / Time.fixedDeltaTime;
            if (next.y != requested.y) velocity.y = (next.y - position.y) / Time.fixedDeltaTime;
            if (velocity != body.linearVelocity) body.linearVelocity = velocity;
        }
    }
}
