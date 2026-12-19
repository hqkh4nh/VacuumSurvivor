using UnityEngine.Events;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>Hiển thị trạng thái kỹ năng trên HUD bằng lớp phủ dọc, số giây và viền báo sẵn sàng.</summary>
    public sealed class SkillSlotView : MonoBehaviour
    {
        [SerializeField] Image iconImage;  // Hình kỹ năng đổi màu khi khóa hoặc đang hồi.
        [SerializeField] Image cooldownFill;  // Lớp phủ dọc biểu diễn phần thời gian còn lại.
        [SerializeField] Image activeBorder;  // Viền báo kỹ năng đang có hiệu lực hoặc vừa hồi xong.
        [SerializeField] Text timerText;  // Nhãn đếm ngược theo giây.
        [SerializeField] Button triggerButton;  // Nút tùy chọn để kích hoạt Space hoặc E bằng chuột.

        // Hai lớp phủ phân biệt đang hồi và đang tác dụng. Kênh cuối của Color32 là độ đục từ 0 đến 255.
        static readonly Color CooldownMaskColor = new Color32(57, 38, 51, 192);
        static readonly Color ActiveMaskColor = new Color32(49, 177, 149, 84);
        // Hai màu nhân với màu gốc của icon. Color nhận các kênh dạng số thực, 1 là giữ nguyên kênh đó.
        static readonly Color CooldownIconTint = new Color(0.84f, 0.88f, 0.92f, 1f);
        static readonly Color LockedIconTint = new Color(0.28f, 0.34f, 0.38f, 0.7f);

        const float FlashDuration = 0.28f;  // Thời lượng lóe viền lúc sẵn sàng, tính bằng giây thực.

        bool wasOnCooldown;  // Khung hình trước còn chờ hồi hay không.
        float flashLeft;  // Số giây còn lại của hiệu ứng lóe viền.
        int cachedTenths = -1;  // Số phần mười giây đã hiện. -1 buộc vẽ nhãn lần đầu.
        bool cachedActive;  // Nhớ trạng thái tác dụng để đổi màu khi chuyển sang hồi.
        bool cachedLocked;  // Chỉ cập nhật hình bị khóa khi mới chuyển vào trạng thái này.

        // Cấu hình Image dạng Filled theo chiều dọc từ dưới lên. Lớp phủ và viền tắt raycastTarget
        // để con trỏ vẫn bấm được nút bên dưới.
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

        // Trả biểu tượng về kích thước gốc nếu bảng bị tắt trong lúc đang lóe sáng.
        void OnDisable()
        {
            flashLeft = 0f;
            if (iconImage != null) iconImage.rectTransform.localScale = Vector3.one;
            if (activeBorder != null) activeBorder.enabled = false;
        }

        /// <summary>
        /// Nối thao tác từ HUD.Start. Gỡ các listener do code gắn trước đó rồi mới thêm hàm mới,
        /// để một lần bấm chỉ gửi một yêu cầu qua liên kết này.
        /// </summary>
        public void BindAction(UnityAction onClick)
        {
            if (triggerButton == null) return;
            triggerButton.onClick.RemoveAllListeners();
            if (onClick != null) triggerButton.onClick.AddListener(onClick);
        }

        /// <summary>
        /// Vẽ từ các mốc thời gian HUD truyền vào, tính theo giây.
        /// Cặp cooldownRemaining/cooldownTotal mô tả hồi chiêu.
        /// Cặp activeRemaining/activeTotal mô tả thời gian tác dụng và được ưu tiên khi isActive bật.
        /// </summary>
        public void SetState(
            float cooldownRemaining,
            float cooldownTotal,
            bool isActive = false,
            float activeRemaining = 0f,
            float activeTotal = 0f,
            bool locked = false)
        {
            // Ô bị khóa phủ kín, làm tối biểu tượng và xóa bộ đếm cũ vì người chơi chưa sở hữu kỹ năng.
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

            // Chừa ngưỡng 0,01 giây để phần dư rất nhỏ không khiến nhãn tiếp tục hiện. Khi E còn tác dụng,
            // dùng thời gian tác dụng dù thời gian hồi cũng đang trôi.
            bool cooling = !isActive && cooldownRemaining > 0.01f;
            // Chỉ lóe một lần khi chuyển từ đang hồi sang sẵn sàng. Khung sau wasOnCooldown đã là false.
            if (isActive || cooling)
                flashLeft = 0f;
            else if (wasOnCooldown)
                flashLeft = FlashDuration;
            wasOnCooldown = cooling;

            if (iconImage != null)
                iconImage.color = cooling ? CooldownIconTint : Color.white;

            // Tỉ lệ còn lại bằng thời gian còn lại chia tổng. Ví dụ Space còn 1,5 trên 3 giây thì phủ nửa ô.
            // Chặn trong khoảng 0 đến 1 và kiểm tra mẫu số trước khi chia.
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

            // Làm tròn lên theo 0,1 giây để thời gian còn lại rất ngắn vẫn hiện 0,1 thay vì 0.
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
                    // Từ 100 phần mười (10 giây) chỉ hiện giây nguyên để vừa ô.
                    // Dưới 10 giây hiện thêm một chữ số lẻ.
                    timerText.text = tenths >= 100 ? (tenths / 10).ToString() : $"{tenths / 10f:0.0}";
                }
            }

            UpdateBorderAndPop(isActive);
        }

        // Hiệu ứng chạy theo thời gian thực. Khi đang dùng, viền nhấp nháy theo sin. Khi vừa hồi xong,
        // độ đục giảm theo phần thời gian lóe còn lại.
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

            // Chỉ phóng to icon con tối đa 14%, giữ nguyên nút
            // cha để không ghi đè hiệu ứng của UIButtonFeedback.
            // Ngưỡng 0,002 tránh gán lại tỉ lệ với chênh lệch quá nhỏ.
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
