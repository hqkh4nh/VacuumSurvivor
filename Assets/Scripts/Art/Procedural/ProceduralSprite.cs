using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Đối tượng gắn component này sẽ tạo hình từ SpriteKind khi khởi tạo.
    /// Với prefab dùng PNG, kiểm tra để tránh ghi đè ảnh đã gán.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ProceduralSprite : MonoBehaviour
    {
        [SerializeField] SpriteKind kind = SpriteKind.DustBunny;  // Dạng hình SpriteFactory sẽ vẽ.
        [SerializeField] Color color = Color.white;  // Màu nền của hình trước khi thêm sáng tối và viền.
        [SerializeField] int pixels = 64;  // Độ phân giải mỗi cạnh của ảnh vuông.

        // Các thuộc tính cho phép công cụ Editor gán thông số vào các trường được lưu trên prefab.
        public SpriteKind Kind { get => kind; set => kind = value; }
        public Color Color { get => color; set => color = value; }
        public int Pixels { get => pixels; set => pixels = value; }

        // Tạo ảnh lúc đối tượng bắt đầu hoạt động. Nếu đổi thông số sau Awake thì cần gọi lại Apply để vẽ lại.
        void Awake() => Apply();

        // Chuyển bộ ba loại hình, màu và kích thước thành sprite rồi gán cho SpriteRenderer cùng đối tượng.
        public void Apply()
        {
            GetComponent<SpriteRenderer>().sprite = SpriteFactory.Build(kind, color, pixels);
        }
    }
}
