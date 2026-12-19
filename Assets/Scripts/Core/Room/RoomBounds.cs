using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Quản lý biên di chuyển và chọn phòng trong scene Game. Mỗi RoomLayout giữ nội thất của một phòng,
    /// còn RoomGeometry nhận các kích thước và tọa độ để tính vị trí hợp lệ.
    /// Các trường [SerializeField] được Unity lưu trong prefab. Khi xem kích thước thực tế,
    /// hãy kiểm tra Inspector vì giá trị đã lưu có thể khác giá trị khởi tạo trong mã.
    /// </summary>
    public class RoomBounds : MonoBehaviour
    {
        // static cho phép camera và vật thể dùng chung RoomBounds.Instance.
        // private set chỉ cho phép lớp này gán giá trị.
        public static RoomBounds Instance { get; private set; }

        [SerializeField] Vector2 size = new Vector2(32f, 24f);  // Kích thước sàn dự phòng khi thiếu layout.
        [SerializeField] float wallThickness = 0.5f;  // Độ dày một bức tường, tính theo đơn vị của phòng.
        [SerializeField] RoomLayout[] layouts;  // Thứ tự phải khớp các phòng ở GameManager.levels.
        [SerializeField] int selectedLayout;  // Chỉ số từ 0, lần lượt là phòng khách, phòng ngủ và bếp.

        // Hai thuộc tính chỉ đọc. Dấu => cho biết kết quả được tính lại mỗi lần truy cập.
        // Nếu không có layout thì ActiveLayout trả null và Size dùng kích thước dự phòng.
        public RoomLayout ActiveLayout => layouts != null && layouts.Length > 0 ? layouts[selectedLayout] : null;
        public Vector2 Size => ActiveLayout != null ? ActiveLayout.Size : size;

        /// <summary>
        /// GameManager.ApplyLevel truyền index vào đây lúc bắt đầu và sau khi hạ boss để sang phòng kế tiếp.
        /// Chọn một trong các bố cục của Room.prefab trong cùng scene Game, rồi mới tìm chỗ trống cho robot.
        /// </summary>
        public void SelectLayout(int index)
        {
            if (layouts == null || layouts.Length == 0) return;
            // Ví dụ yêu cầu index = 5 khi chỉ có ba phòng thì Clamp chọn 2. Với index = 1,
            // ba lệnh SetActive nhận false, true, false. Tắt phòng cũ cũng tắt collider của nó.
            selectedLayout = Mathf.Clamp(index, 0, layouts.Length - 1);
            for (int i = 0; i < layouts.Length; i++) layouts[i].gameObject.SetActive(i == selectedLayout);
            // Đồng bộ Transform với vật lý 2D để có thể đọc đúng bounds của nội thất ngay trong khung này.
            Physics2D.SyncTransforms();
        }

        // lossyScale tính cả tỉ lệ của đối tượng cha.
        // Lấy trị tuyệt đối để kích thước luôn không âm khi lật hình.
        Vector2 Scale => new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        // Rect nhận góc dưới trái và kích thước. Từ tâm phòng, trừ nửa kích thước để tìm góc đó.
        public Rect Area => new Rect((Vector2)transform.position - Vector2.Scale(Size, Scale) * 0.5f, Vector2.Scale(Size, Scale));
        // OuterArea tính cả tường. Với sàn 32 × 24, tường dày 0,5 và scale 1, vùng này rộng 33 và cao 25.
        public Rect OuterArea
        {
            get
            {
                Vector2 outerSize = Vector2.Scale(Size + Vector2.one * (wallThickness * 2f), Scale);
                return new Rect((Vector2)transform.position - outerSize * 0.5f, outerSize);
            }
        }

        // Mở phòng đầu tiên khi tạo scene. Chỉ xóa Instance nếu nó vẫn trỏ tới chính đối tượng bị hủy.
        void Awake() { Instance = this; SelectLayout(0); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Giữ tâm point cách mép sàn ít nhất radius trên cả hai trục. Bán kính bằng 0 chỉ giới hạn một điểm.
        /// </summary>
        public Vector2 Clamp(Vector2 point, float radius = 0f) => RoomGeometry.Clamp(Area, point, Vector2.one * radius);

        /// <summary>
        /// Kẹp point vào biên sàn trước khi tìm chỗ trống giữa nội thất. GameManager dùng kết quả này khi
        /// chuyển phòng vì vị trí an toàn ở phòng cũ có thể nằm trong tủ của phòng mới.
        /// </summary>
        public Vector2 ClearPosition(Vector2 point, float radius = 0f)
        {
            var position = Clamp(point, radius);
            return ActiveLayout != null ? ActiveLayout.ClearPosition(position, radius, Area) : position;
        }

        /// <summary>
        /// Ước lượng bán kính trong thế giới từ CircleCollider2D.
        /// Không có collider tròn thì xử lý như một điểm.
        /// </summary>
        public static float RadiusOf(GameObject body)
        {
            var circle = body.GetComponent<CircleCollider2D>();
            if (circle == null) return 0f;
            // Lấy trục lớn hơn khi scale không đều. Boss có bán kính gốc 0,6 và scale 2,5 chiếm 1,5 đơn vị.
            var scale = body.transform.lossyScale;
            return circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        }

        /// <summary>Sửa vị trí khi vật vừa bị đẩy ra ngoài, sau đó giới hạn cả bước vật lý sắp tới.</summary>
        public void Constrain(Rigidbody2D body)
        {
            float radius = RadiusOf(body.gameObject);
            Vector2 position = Clamp(body.position, radius);  // Tâm hợp lệ ở đầu bước.
            Vector2 velocity = body.linearVelocity;  // Vận tốc hiện tại, đơn vị thế giới/giây.
            // requested là đích dự kiến sau một bước vật lý dài fixedDeltaTime giây.
            // next là đích đã kẹp vào phòng.
            Vector2 requested = position + velocity * Time.fixedDeltaTime;
            Vector2 next = Clamp(requested, radius);
            if (body.position != position) body.position = position;
            // Tính ngược vận tốc bằng quãng đường cho phép chia cho thời gian. Nếu còn 0,1 đơn vị đến mép
            // và bước dài 0,02 giây, vận tốc tối đa theo hướng đó là 0,1 / 0,02 = 5.
            // Chỉ sửa trục vượt biên để vật vẫn trượt dọc tường.
            if (next.x != requested.x) velocity.x = (next.x - position.x) / Time.fixedDeltaTime;
            if (next.y != requested.y) velocity.y = (next.y - position.y) / Time.fixedDeltaTime;
            if (velocity != body.linearVelocity) body.linearVelocity = velocity;
        }
    }
}
