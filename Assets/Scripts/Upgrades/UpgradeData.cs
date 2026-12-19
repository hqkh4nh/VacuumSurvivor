using UnityEngine;

namespace VacuumSurvivor
{
    // Mã nhận diện tác dụng của thẻ. Xem UpgradeManager.ApplyEffect để biết component nhận thay đổi.
    public enum UpgradeType
    {
        // Nhóm đầu lần lượt nâng cấp lực hút, dung lượng pin, tốc độ, tầm nhặt bụi và sát thương hút.
        SuctionLevel, MaxBattery, MoveSpeed, MagnetRadius, SuctionDamage,
        // Năm loại vũ khí còn lại dùng chung cơ chế mở khóa rồi nâng cấp.
        // Hai mục cuối thay đổi kỹ năng Space và E.
        OrbitWeapon, ProjectileWeapon, TrailWeapon, LaserWeapon, PushWeapon, Dash, MagnetBoost
    }

    /// <summary>
    /// Mỗi asset ScriptableObject chứa nội dung và thông số một thẻ. Lần chọn đầu dùng valuePerLevel[0].
    /// </summary>
    [CreateAssetMenu(menuName = "VacuumSurvivor/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public UpgradeType type;  // Nhánh hiệu ứng mà UpgradeManager sẽ áp dụng.
        public string title;  // Tiêu đề hiển thị trên thẻ.
        [TextArea] public string description;  // Lời giải thích cho người chơi. TextArea cho phép nhập nhiều dòng.
        public Sprite icon;  // Ảnh của thẻ đã gán trong Inspector.
        public float[] valuePerLevel = { 1f };  // Giá trị tại từng lần chọn, phần tử 0 dùng cho lần đầu.
        public int maxLevel = 5;  // Số lần được chọn trước khi thẻ ra khỏi danh sách bốc.
    }
}
