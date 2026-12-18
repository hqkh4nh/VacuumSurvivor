using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Đổi kích thước nút theo rê chuột, chọn bằng bàn phím hoặc nhấn giữ. Hiệu ứng vẫn chạy khi trận tạm dừng.
    [RequireComponent(typeof(Selectable))]
    public sealed class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] float hoverScale = 1.045f;
        [SerializeField] float pressedScale = 0.965f;
        [SerializeField] float speed = 16f;

        Selectable selectable;
        Vector3 baseScale = Vector3.one;
        bool hovered;
        bool selected;
        bool pressed;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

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
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) { selected = false; pressed = false; }
    }
}
