using System;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Hiển thị sáu ô vũ khí và cấp tương ứng. Mỗi ô liên kết với vũ khí bằng WeaponKind.
    public sealed class EquipmentBarView : MonoBehaviour
    {
        [Serializable]
        public struct SlotRef
        {
            public WeaponKind kind;
            public Image frameImage;
            public Image iconImage;
            public GameObject levelBadge;
            public Image badgeBg;
            public Text levelText;
        }

        [SerializeField] SlotRef[] slots;

        static readonly Color OwnedFrameTint = Color.white;
        static readonly Color EmptyFrameTint = new Color32(100, 73, 77, 116);

        // Khung luôn có mặt, còn hình và nhãn cấp chỉ hiện khi đã sở hữu. Đạt MaxLevel thì đổi sang nhãn MAX.
        public void Refresh(WeaponManager weapons)
        {
            if (slots == null || weapons == null) return;

            foreach (var slot in slots)
            {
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
