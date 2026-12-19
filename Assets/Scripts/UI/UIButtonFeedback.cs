using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Đổi kích thước nút theo rê chuột, chọn bằng bàn phím hoặc nhấn giữ. Hiệu ứng vẫn chạy khi trận tạm dừng.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] float hoverScale = 1.045f;  // Phóng to 4,5% khi trỏ chuột hoặc chọn bằng bàn phím.
        [SerializeField] float pressedScale = 0.965f;  // Thu còn 96,5% kích thước gốc khi nhấn giữ.
        [SerializeField] float speed = 16f;  // Tốc độ tiến về tỉ lệ đích. Số lớn làm nút phản hồi nhanh hơn.

        Selectable selectable;  // Đọc cờ interactable của nút để tắt hiệu ứng khi nút bị khóa.
        Vector3 baseScale = Vector3.one;  // Tỉ lệ trong prefab, dùng làm mốc cho mọi lần phóng to và thu nhỏ.
        bool hovered;  // Con trỏ đang ở trong vùng nhận sự kiện.
        bool selected;  // EventSystem đang chọn nút, kể cả khi dùng bàn phím.
        bool pressed;  // Người dùng đang nhấn giữ nút chuột trái.

        // RequireComponent bảo đảm đối tượng có Selectable. Lưu tham chiếu một lần để Update dùng lại.
        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        // Khi đóng bảng, xóa cả trạng thái và hiệu ứng để lần mở sau nút có kích thước ban đầu.
        void OnDisable()
        {
            hovered = selected = pressed = false;
            transform.localScale = baseScale;
        }

        // Nút bị khóa trở về kích thước gốc. Khi nhiều trạng thái trùng nhau, ưu tiên trạng thái đang nhấn.
        void Update()
        {
            bool active = selectable == null || selectable.interactable;
            float factor = !active ? 1f : pressed ? pressedScale : (hovered || selected) ? hoverScale : 1f;
            Vector3 target = baseScale * factor;
            // t là phần quãng đường còn lại cần đi trong khung này.
            // Công thức mũ giúp tốc độ mượt khi FPS thay đổi.
            // Dùng thời gian thực để các nút Tiếp tục và Chơi lại vẫn phản hồi khi timeScale bằng 0.
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, target, t);
        }

        // Các sự kiện chỉ cập nhật cờ để Update nội suy kích thước liên tục, tránh nhảy đột ngột.
        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) pressed = true;
        }
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
        // Nhận và mất lựa chọn qua EventSystem độc lập với thao tác đưa chuột vào và ra khỏi nút.
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) { selected = false; pressed = false; }
    }
}
