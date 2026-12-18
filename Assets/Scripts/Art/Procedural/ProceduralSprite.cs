using UnityEngine;

namespace VacuumSurvivor
{
    /// Đối tượng gắn component này sẽ tạo hình từ SpriteKind khi khởi tạo. Với prefab dùng PNG, kiểm tra để tránh ghi đè ảnh đã gán.
    [RequireComponent(typeof(SpriteRenderer))]
    public class ProceduralSprite : MonoBehaviour
    {
        [SerializeField] SpriteKind kind = SpriteKind.DustBunny;
        [SerializeField] Color color = Color.white;
        [SerializeField] int pixels = 64;

        public SpriteKind Kind { get => kind; set => kind = value; }
        public Color Color { get => color; set => color = value; }
        public int Pixels { get => pixels; set => pixels = value; }

        void Awake() => Apply();

        public void Apply()
        {
            GetComponent<SpriteRenderer>().sprite = SpriteFactory.Build(kind, color, pixels);
        }
    }
}
