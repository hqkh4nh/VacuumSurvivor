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
        static readonly Color EmptyFrameTint = new Color(0.30f, 0.44f, 0.47f, 0.55f);
        static readonly Color NormalBadgeColor = new Color(0.08f, 0.22f, 0.25f, 0.95f);
        static readonly Color MaxBadgeColor = new Color(0.86f, 0.62f, 0.16f, 0.98f);
        static readonly Color NormalBadgeText = new Color(0.59f, 0.98f, 0.83f, 1f);
        static readonly Color MaxBadgeText = new Color(0.11f, 0.08f, 0.06f, 1f);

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
                    slot.levelText.color = maxed ? MaxBadgeText : NormalBadgeText;
                    if (slot.badgeBg != null)
                        slot.badgeBg.color = maxed ? MaxBadgeColor : NormalBadgeColor;
                }
            }
        }
    }
}
