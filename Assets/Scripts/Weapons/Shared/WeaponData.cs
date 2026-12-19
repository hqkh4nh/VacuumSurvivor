using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Asset chứa tên và giới hạn cấp. SuctionWeapon còn đọc hai mảng sát thương mỗi giây và bán kính từ đây.
    /// </summary>
    [CreateAssetMenu(menuName = "VacuumSurvivor/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string weaponName = "Weapon";  // Tên nhận diện cấu hình trong dự án.
        public int maxLevel = 5;  // Cấp trần được dùng bởi WeaponBase và nhãn MAX trên HUD.
        public float[] dps = { 4f, 5.5f, 7f, 8.5f, 10f };  // Sát thương mỗi giây của lực hút theo cấp.
        public float[] radius = { 1.5f, 1.8f, 2.1f, 2.45f, 2.8f };  // Bán kính hút theo cấp, đơn vị thế giới.
    }
}
