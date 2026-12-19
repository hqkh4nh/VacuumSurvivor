using System;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>Hiển thị sáu ô vũ khí và cấp tương ứng. Mỗi ô liên kết với vũ khí bằng WeaponKind.</summary>
    public sealed class EquipmentBarView : MonoBehaviour
    {
        // Serializable giúp Unity lưu từng bộ tham chiếu trong mảng slots của prefab HUD.
        [Serializable]
        public struct SlotRef
        {
            public WeaponKind kind;  // Khóa tra cứu vũ khí, độc lập với vị trí ô.
            public Image frameImage;  // Khung luôn có mặt, đổi màu theo trạng thái sở hữu.
            public Image iconImage;  // Hình đã gán sẵn, chỉ bật khi có vũ khí.
            public GameObject levelBadge;  // Đối tượng cha của nhãn cấp.
            public Image badgeBg;  // Nền đổi màu khi đạt cấp tối đa.
            public Text levelText;  // Nội dung dạng Lv1, Lv2 hoặc MAX.
        }

        [SerializeField] SlotRef[] slots;  // Mỗi phần tử nối một loại vũ khí với một ô trên HUD.

        // Trắng giữ nguyên màu gốc của khung. Khung trống có alpha 116/255 nên mờ hơn.
        static readonly Color OwnedFrameTint = Color.white;
        static readonly Color EmptyFrameTint = new Color32(100, 73, 77, 116);

        // Khung luôn có mặt, còn hình và nhãn cấp chỉ hiện khi đã sở hữu. Đạt MaxLevel thì đổi sang nhãn MAX.
        public void Refresh(WeaponManager weapons)
        {
            if (slots == null || weapons == null) return;

            foreach (var slot in slots)
            {
                // Có component trên robot chưa đủ để hiện biểu tượng, vì vũ khí có thể đang chờ mở khóa.
                var match = weapons.GetWeapon(slot.kind);
                bool owned = match != null && match.Owned;
                if (slot.frameImage != null)
                    slot.frameImage.color = owned ? OwnedFrameTint : EmptyFrameTint;

                if (slot.iconImage != null)
                {
                    slot.iconImage.enabled = owned;
                    slot.iconImage.color = Color.white;
                }

                if (slot.levelBadge != null)
                    slot.levelBadge.SetActive(owned);

                if (owned && slot.levelText != null)
                {
                    // Dùng MaxLevel của từng vũ khí để một ô vẫn đúng khi dữ liệu giới hạn cấp thay đổi.
                    bool maxed = match.Level >= match.MaxLevel;
                    slot.levelText.text = maxed ? "MAX" : $"Lv{match.Level}";
                    slot.levelText.color = maxed ? UITheme.Ink : UITheme.Cream;
                    if (slot.badgeBg != null)
                        slot.badgeBg.color = maxed ? UITheme.Honey : UITheme.Teal;
                }
            }
        }
    }
}
