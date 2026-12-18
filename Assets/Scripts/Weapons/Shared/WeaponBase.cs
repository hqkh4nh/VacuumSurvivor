using UnityEngine;

namespace VacuumSurvivor
{
    /// Trạng thái chung của vũ khí tự động. Mỗi lớp con quyết định thời điểm và cách đánh trong Update.
    public abstract class WeaponBase : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;
        [SerializeField] bool owned;

        public WeaponData Data { get => data; set => data = value; }
        public abstract WeaponKind Kind { get; }
        public bool Owned { get => owned; set => owned = value; }
        // Level bắt đầu ở 1 cả khi chưa mở khóa. Phải xét thêm Owned mới biết robot dùng được vũ khí nào.
        protected bool CanFire => Owned && GameManager.IsPlaying;
        public int Level { get; private set; } = 1;
        public int MaxLevel => data != null ? data.maxLevel : 1;

        // Cấp tối đa lấy từ asset. Lớp con có thể ghi đè OnLevelChanged để cập nhật hình, ví dụ xếp lại chổi.
        public void LevelUp()
        {
            if (Level < MaxLevel) Level++;
            OnLevelChanged();
        }

        protected virtual void OnLevelChanged() { }
    }
}
