using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Hiện thông báo hoàn thành phòng trong lúc GameManager chuyển sang phòng kế tiếp.
    /// Dùng thời gian thực vì lúc này game đang dừng.
    /// </summary>
    public class LevelBanner : MonoBehaviour
    {
        [SerializeField] GameObject root;  // Bảng nằm giữa Canvas, chỉ bật trong lúc chuyển phòng.
        [SerializeField] Text label;  // Nội dung thông báo phòng vừa hoàn thành.
        int nextRoom;  // Chỉ số phòng sắp vào, bắt đầu từ 0.
        bool showing;  // Nhớ bảng đã hiện để không lặp hiệu ứng mỗi khung hình.

        // Tắt riêng root để component vẫn hoạt động và nhận thông báo khi sang phòng.
        void Awake() => root.SetActive(false);

        // Đăng ký và hủy cùng một hàm nhận sự kiện theo vòng đời của component.
        void OnEnable() => GameEvents.LevelChanged += OnLevelChanged;
        void OnDisable() => GameEvents.LevelChanged -= OnLevelChanged;

        // Sự kiện gửi cả tên lẫn chỉ số. Bảng chỉ cần chỉ số để chọn câu thông báo.
        void OnLevelChanged(int index, string name)
        {
            nextRoom = index;
        }

        // Chỉ hiển thị trong Transition để lần vào phòng đầu tiên không hiện thông báo vượt màn.
        void Update()
        {
            // shouldShow là trạng thái mong muốn, showing là trạng thái đang hiển thị.
            // Chỉ bắt đầu hiệu ứng khi chuyển từ ẩn sang hiện.
            bool shouldShow = GameManager.Instance != null &&
                              GameManager.Instance.Current == GameManager.State.Transition;
            if (shouldShow && !showing)
            {
                // nextRoom = 1 nghĩa là sắp vào phòng ngủ nên thông báo nhắc tới phòng khách vừa xong.
                label.text = nextRoom == 1 ? "Xong phòng khách rồi!" : "Còn mỗi cái bếp.";
                root.SetActive(true);
                // Hiệu ứng hiện dần kéo dài 0,36 giây.
                // Tổng thời gian chuyển phòng do GameManager.TransitionDuration quy định, hiện là 2 giây.
                PanelEntrance.Play(root, 0.36f);
                showing = true;
            }
            else if (!shouldShow && showing)
            {
                root.SetActive(false);
                showing = false;
            }
        }
    }
}
