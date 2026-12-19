using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Quản lý các vũ khí gắn sẵn trên robot.
    /// UpgradeManager thay đổi trạng thái, EquipmentBarView đọc lại để hiển thị.
    /// </summary>
    public class WeaponManager : MonoBehaviour
    {
        WeaponBase[] weapons;  // Danh sách component vũ khí trên robot, gồm cả loại chưa sở hữu.

        // true cho phép tìm cả component trên đối tượng con đang tắt.
        void Awake() => weapons = GetComponentsInChildren<WeaponBase>(true);

        // Tra theo mã kind để không phụ thuộc thứ tự đối tượng con.
        // Trả null nếu robot thiếu component tương ứng.
        public WeaponBase GetWeapon(WeaponKind kind)
        {
            foreach (var weapon in weapons)
                if (weapon != null && weapon.Kind == kind) return weapon;
            return null;
        }

        // Lần đầu chỉ mở khóa ở cấp 1. Những lần chọn sau mới tăng cấp, rồi báo HUD cập nhật.
        public void AcquireOrUpgrade(WeaponKind kind)
        {
            var weapon = GetWeapon(kind);
            if (weapon == null) return;

            if (weapon.Owned) weapon.LevelUp();
            else weapon.Owned = true;
            GameEvents.RaiseWeapons();
        }
    }
}
