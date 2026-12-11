using System;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Square skill slot with vertical cooldown fill, active pulse, ready flash, and optional click trigger.
    public sealed class SkillSlotView : MonoBehaviour
    {
        [SerializeField] UnityEngine.UI.Image iconImage;
        [SerializeField] UnityEngine.UI.Image cooldownFill;
        [SerializeField] UnityEngine.UI.Image activeBorder;
        [SerializeField] UnityEngine.UI.Text timerText;
        [SerializeField] UnityEngine.UI.Text keyBadgeText;
        [SerializeField] UnityEngine.UI.Button triggerButton;

        static readonly Color CooldownMaskColor = new Color(0.02f, 0.06f, 0.10f, 0.74f);
        static readonly Color ActiveMaskColor = new Color(0.32f, 0.92f, 1f, 0.24f);
        static readonly Color ActiveBorderColor = new Color(0.42f, 0.95f, 1f, 0.95f);
        static readonly Color ReadyFlashColor = new Color(0.59f, 0.98f, 0.83f, 0.95f);
        static readonly Color CooldownIconTint = new Color(0.84f, 0.88f, 0.92f, 1f);
        static readonly Color LockedIconTint = new Color(0.28f, 0.34f, 0.38f, 0.7f);
        static readonly Color ActiveTimerColor = new Color(0.59f, 0.98f, 1f, 1f);

        const float FlashDuration = 0.28f;

        bool wasOnCooldown;
        float flashLeft;
        int cachedTenths = -1;
        bool cachedActive;
        bool cachedLocked;

        void Awake()
        {
            if (cooldownFill != null)
            {
                cooldownFill.type = UnityEngine.UI.Image.Type.Filled;
                cooldownFill.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
                cooldownFill.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Bottom;
                cooldownFill.fillAmount = 0f;
                cooldownFill.raycastTarget = false;
            }
            if (activeBorder != null)
            {
                activeBorder.enabled = false;
                activeBorder.raycastTarget = false;
            }
            if (timerText != null) timerText.enabled = false;
        }

        void OnDisable()
        {
            flashLeft = 0f;
            if (iconImage != null) iconImage.rectTransform.localScale = Vector3.one;
            if (activeBorder != null) activeBorder.enabled = false;
        }

        public void BindAction(Action onClick)
        {
            if (triggerButton == null) return;
            triggerButton.onClick.RemoveAllListeners();
            if (onClick != null) triggerButton.onClick.AddListener(() => onClick());
        }

        public void SetKeyLabel(string label)
        {
            if (keyBadgeText != null) keyBadgeText.text = label;
        }

        /// Updates vertical fill, countdown label, and active/ready visual feedback.
        public void SetState(
            float cooldownRemaining,
            float cooldownTotal,
            bool isActive = false,
            float activeRemaining = 0f,
            float activeTotal = 0f,
            bool locked = false)
        {
            if (locked)
            {
                if (!cachedLocked)
                {
                    cachedLocked = true;
                    wasOnCooldown = false;
                    flashLeft = 0f;
                    cachedTenths = -1;
                    cachedActive = false;
                    if (iconImage != null)
                    {
                        iconImage.color = LockedIconTint;
                        iconImage.rectTransform.localScale = Vector3.one;
                    }
                    if (cooldownFill != null)
                    {
                        cooldownFill.color = CooldownMaskColor;
                        cooldownFill.fillAmount = 1f;
                    }
                    if (timerText != null) timerText.enabled = false;
                    if (activeBorder != null) activeBorder.enabled = false;
                }
                return;
            }
            cachedLocked = false;

            bool cooling = !isActive && cooldownRemaining > 0.01f;
            if (isActive || cooling)
                flashLeft = 0f;
            else if (wasOnCooldown)
                flashLeft = FlashDuration;
            wasOnCooldown = cooling;

            if (iconImage != null)
                iconImage.color = cooling ? CooldownIconTint : Color.white;

            if (cooldownFill != null)
            {
                if (isActive)
                {
                    cooldownFill.color = ActiveMaskColor;
                    cooldownFill.fillAmount = activeTotal > 0.01f ? Mathf.Clamp01(activeRemaining / activeTotal) : 1f;
                }
                else if (cooling)
                {
                    cooldownFill.color = CooldownMaskColor;
                    cooldownFill.fillAmount = cooldownTotal > 0.01f ? Mathf.Clamp01(cooldownRemaining / cooldownTotal) : 0f;
                }
                else
                {
                    cooldownFill.fillAmount = 0f;
                }
            }

            int tenths = isActive
                ? Mathf.CeilToInt(activeRemaining * 10f)
                : cooling ? Mathf.CeilToInt(cooldownRemaining * 10f) : 0;

            if (timerText != null && (tenths != cachedTenths || isActive != cachedActive))
            {
                cachedTenths = tenths;
                cachedActive = isActive;
                if (tenths <= 0)
                {
                    timerText.enabled = false;
                }
                else
                {
                    timerText.enabled = true;
                    timerText.color = isActive ? ActiveTimerColor : Color.white;
                    timerText.text = tenths >= 100 ? (tenths / 10).ToString() : $"{tenths / 10f:0.0}";
                }
            }

            UpdateBorderAndPop(isActive);
        }

        void UpdateBorderAndPop(bool isActive)
        {
            if (flashLeft > 0f)
                flashLeft = Mathf.Max(0f, flashLeft - Time.unscaledDeltaTime);

            if (activeBorder != null)
            {
                if (isActive)
                {
                    activeBorder.enabled = true;
                    var c = ActiveBorderColor;
                    c.a = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
                    activeBorder.color = c;
                }
                else if (flashLeft > 0f)
                {
                    activeBorder.enabled = true;
                    var c = ReadyFlashColor;
                    c.a = flashLeft / FlashDuration;
                    activeBorder.color = c;
                }
                else if (activeBorder.enabled)
                {
                    activeBorder.enabled = false;
                }
            }

            // Pop the child icon so this does not fight UIButtonFeedback scaling on the slot root.
            if (iconImage != null)
            {
                float targetScale = flashLeft > 0f ? 1f + 0.14f * (flashLeft / FlashDuration) : 1f;
                var rt = iconImage.rectTransform;
                if (Mathf.Abs(rt.localScale.x - targetScale) > 0.002f)
                    rt.localScale = Vector3.one * targetScale;
            }
        }
    }
}
