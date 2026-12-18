using UnityEngine.Events;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Hiển thị trạng thái kỹ năng trên HUD bằng lớp phủ dọc, số giây và viền báo sẵn sàng.
    public sealed class SkillSlotView : MonoBehaviour
    {
        [SerializeField] Image iconImage;
        [SerializeField] Image cooldownFill;
        [SerializeField] Image activeBorder;
        [SerializeField] Text timerText;
        [SerializeField] Button triggerButton;

        static readonly Color CooldownMaskColor = new Color32(57, 38, 51, 192);
        static readonly Color ActiveMaskColor = new Color32(49, 177, 149, 84);
        static readonly Color CooldownIconTint = new Color(0.84f, 0.88f, 0.92f, 1f);
        static readonly Color LockedIconTint = new Color(0.28f, 0.34f, 0.38f, 0.7f);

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
                cooldownFill.type = Image.Type.Filled;
                cooldownFill.fillMethod = Image.FillMethod.Vertical;
                cooldownFill.fillOrigin = (int)Image.OriginVertical.Bottom;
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

        // Nối thao tác bấm vào hàm HUD truyền đến, dùng chung quy tắc với phím Space hoặc E.
        public void BindAction(UnityAction onClick)
        {
            if (triggerButton == null) return;
            triggerButton.onClick.RemoveAllListeners();
            if (onClick != null) triggerButton.onClick.AddListener(onClick);
        }

        /// Phân biệt khóa, đang dùng, đang hồi và sẵn sàng. Ưu tiên thời gian tác dụng khi kỹ năng vẫn còn hiệu lực.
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
            // Chỉ lóe viền đúng lúc vừa hồi xong. Nếu luôn bật lúc sẵn sàng thì viền sẽ sáng liên tục.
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

            // Lưu số phần mười giây đã hiển thị để tránh tạo chuỗi mới mỗi khung hình khi giá trị chưa đổi.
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
                    timerText.color = isActive ? UITheme.Honey : UITheme.Cream;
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
                    var c = UITheme.Mint;
                    c.a = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
                    activeBorder.color = c;
                }
                else if (flashLeft > 0f)
                {
                    activeBorder.enabled = true;
                    var c = UITheme.Honey;
                    c.a = flashLeft / FlashDuration;
                    activeBorder.color = c;
                }
                else if (activeBorder.enabled)
                {
                    activeBorder.enabled = false;
                }
            }

            // Phóng to riêng hình con để không ghi đè tỉ lệ mà UIButtonFeedback áp dụng lên cả ô.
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
