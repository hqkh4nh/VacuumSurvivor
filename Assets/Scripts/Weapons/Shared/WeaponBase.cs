using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Trạng thái chung của vũ khí tự động. Mỗi lớp con quyết định thời điểm và cách đánh trong Update.
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;  // Thông số dùng chung của loại vũ khí, gán từ Inspector.
        [SerializeField] bool owned;  // Cờ sở hữu riêng trong ván hiện tại.

        public WeaponData Data { get => data; set => data = value; }  // Cho phép công cụ dựng scene gán asset.
        public abstract WeaponKind Kind { get; }  // Lớp con cung cấp mã để tìm đúng vũ khí.
        public bool Owned { get => owned; set => owned = value; }  // Lần lấy thẻ đầu sẽ bật cờ này nếu đang khóa.
        // Level có thể bằng 1 ngay cả khi chưa mở khóa. CanFire yêu cầu vừa sở hữu vừa ở trạng thái Playing.
        // Bảng nâng cấp dừng thời gian riêng bằng timeScale nên
        // một số vũ khí còn xét thêm thời gian trong Update.
        protected bool CanFire => Owned && GameManager.IsPlaying;
        public int Level { get; private set; } = 1;  // Cấp hiện tại. Mở khóa lần đầu dùng luôn cấp 1.
        public int MaxLevel => data != null ? data.maxLevel : 1;  // Khi thiếu dữ liệu thì dừng ở cấp 1.

        // Cấp tối đa lấy từ asset. Lớp con có thể ghi đè OnLevelChanged để cập nhật hình, ví dụ xếp lại chổi.
        public void LevelUp()
        {
            if (Level < MaxLevel) Level++;
            OnLevelChanged();
        }

        // Điểm cho lớp con bổ sung xử lý sau khi nâng.
        // Ví dụ OrbitWeapon xếp lại các đầu chổi theo số lượng mới.
        protected virtual void OnLevelChanged() { }
    }
}
