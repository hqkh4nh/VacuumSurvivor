using UnityEngine;
using UnityEngine.EventSystems;

namespace VacuumSurvivor
{
    /// Chỉ di chuyển phần hình của thẻ để vùng bắt chuột đứng yên và không bị nhấp nháy ở mép.
    [DisallowMultipleComponent]
    public sealed class UpgradeCardFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] RectTransform visual;
        [SerializeField] GameObject highlightBorder;
        [SerializeField] float lift = 6f;
        [SerializeField] float response = 12f;

        Vector2 restPosition;
        Vector3 restScale;
        bool ready, hovered, selected, pressed;
        float highlight, depression;

        void Awake()
        {
            restPosition = visual.anchoredPosition;
            restScale = visual.localScale;
            ready = true;
        }

        // Rê chuột và chọn bằng bàn phím đều bật viền. Nhấn xuống thu nhỏ mặt thẻ theo thời gian thực.
        void Update()
        {
            if (highlightBorder != null) highlightBorder.SetActive(hovered || selected);
            highlight = Mathf.MoveTowards(highlight, hovered || selected ? 1f : 0f, Time.unscaledDeltaTime * response);
            depression = Mathf.MoveTowards(depression, pressed ? 1f : 0f, Time.unscaledDeltaTime * response);
            visual.anchoredPosition = restPosition + Vector2.up * (lift * highlight);
            visual.localScale = restScale * Mathf.Lerp(1f, 0.985f, depression);
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) { selected = false; pressed = false; }

        // Xóa trạng thái tương tác cũ vì cùng thẻ sẽ dùng lại cho lần lên cấp tiếp theo.
        void OnDisable()
        {
            hovered = selected = pressed = false;
            highlight = depression = 0f;
            if (highlightBorder != null) highlightBorder.SetActive(false);
            if (!ready) return;
            visual.anchoredPosition = restPosition;
            visual.localScale = restScale;
        }
    }
}
