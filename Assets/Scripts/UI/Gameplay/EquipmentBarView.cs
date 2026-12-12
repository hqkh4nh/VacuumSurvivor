using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Displays the player's 6 weapon slots as compact square icon tiles with level badges.
    public sealed class EquipmentBarView : MonoBehaviour
    {
        [Serializable]
        public struct SlotRef
        {
            public WeaponKind kind;
            public UnityEngine.UI.Image frameImage;
            public UnityEngine.UI.Image iconImage;
            public GameObject levelBadge;
            public UnityEngine.UI.Image badgeBg;
            public UnityEngine.UI.Text levelText;
        }

        [SerializeField] SlotRef[] slots;

        static readonly Color OwnedFrameTint = Color.white;
        static readonly Color EmptyFrameTint = new Color32(100, 73, 77, 116);

        public void Refresh(IReadOnlyList<WeaponBase> weapons)
        {
            if (slots == null || weapons == null) return;

            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                WeaponBase match = null;
                for (int w = 0; w < weapons.Count; w++)
                {
                    if (weapons[w] != null && weapons[w].Kind == slot.kind)
                    {
                        match = weapons[w];
                        break;
                    }
                }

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
