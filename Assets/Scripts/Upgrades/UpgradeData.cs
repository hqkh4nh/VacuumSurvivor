using UnityEngine;

namespace VacuumSurvivor
{
    // Mã nhận diện tác dụng của thẻ. Xem UpgradeManager.ApplyEffect để biết component nhận thay đổi.
    public enum UpgradeType
    {
        SuctionLevel, MaxBattery, MoveSpeed, MagnetRadius, SuctionDamage,
        OrbitWeapon, ProjectileWeapon, TrailWeapon, LaserWeapon, PushWeapon, Dash, MagnetBoost
    }

    /// Mỗi asset ScriptableObject chứa nội dung và thông số một thẻ. Lần chọn đầu dùng valuePerLevel[0].
    [CreateAssetMenu(menuName = "VacuumSurvivor/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public UpgradeType type;
        public string title;
        [TextArea] public string description;
        public Sprite icon;
        public float[] valuePerLevel = { 1f };
        public int maxLevel = 5;
    }
}
