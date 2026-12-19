using UnityEngine;
using UnityEngine.EventSystems;

namespace VacuumSurvivor
{
    /// <summary>Chỉ di chuyển phần hình của thẻ để vùng bắt chuột đứng yên và không bị nhấp nháy ở mép.</summary>
    [DisallowMultipleComponent]
    public sealed class UpgradeCardFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] RectTransform visual;  // Mặt thẻ con được nâng lên trong vùng bấm cố định của thẻ cha.
        [SerializeField] GameObject highlightBorder;  // Viền vàng bật khi trỏ vào hoặc chọn thẻ.
        [SerializeField] float lift = 6f;  // Độ nâng tối đa theo trục Y, tính bằng đơn vị của Canvas.
        [SerializeField] float response = 12f;  // Tốc độ đổi trạng thái. Đi từ 0 đến 1 mất khoảng 1/12 giây.

        Vector2 restPosition;  // Vị trí gốc so với điểm neo của mặt thẻ.
        Vector3 restScale;  // Tỉ lệ gốc của prefab, có thể khác Vector3.one.
        // ready cho biết đã lưu vị trí và tỉ lệ gốc. Ba cờ tiếp theo lần lượt lưu trạng thái con trỏ đang
        // ở trên thẻ, EventSystem đang chọn thẻ và người dùng đang nhấn giữ.
        bool ready, hovered, selected, pressed;
        float highlight, depression;  // Mức nâng và mức nhấn hiện tại, mỗi giá trị nằm trong [0, 1].

        // Awake chạy trước lần cập nhật đầu tiên. Lấy mốc một lần để mỗi lần rê chuột đều nâng từ cùng vị trí.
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
            // MoveTowards tiến dần tới 0 hoặc 1, mỗi khung đi tối đa response × số giây thực đã trôi qua.
            // Bảng nâng cấp dừng thời gian trong game nên dùng unscaledDeltaTime để thẻ vẫn chuyển động.
            highlight = Mathf.MoveTowards(highlight, hovered || selected ? 1f : 0f, Time.unscaledDeltaTime * response);
            depression = Mathf.MoveTowards(depression, pressed ? 1f : 0f, Time.unscaledDeltaTime * response);
            // Hai hiệu ứng độc lập. Khi nhấn hết mức,
            // mặt thẻ còn 98,5% kích thước gốc và vẫn có thể đang nâng lên.
            visual.anchoredPosition = restPosition + Vector2.up * (lift * highlight);
            visual.localScale = restScale * Mathf.Lerp(1f, 0.985f, depression);
        }

        // EventSystem gọi các hàm này. Chỉ nút trái tạo hiệu ứng nhấn.
        // Rời thẻ hoặc mất chọn cũng phải bỏ trạng thái nhấn vì chuột có thể được thả ở nơi khác.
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
