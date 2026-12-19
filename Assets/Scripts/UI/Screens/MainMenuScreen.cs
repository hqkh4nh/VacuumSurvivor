using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Điều khiển prefab MainMenuScreen trên Canvas. Bắt đầu đọc từ PlayButton → On Click → PlayGame,
    /// sau đó xem cách mở và đóng hai bảng phụ mà vẫn giữ lựa chọn của người chơi.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] GameObject instructions;  // Bảng hướng dẫn được gán trong Inspector.
        [SerializeField] GameObject highScores;  // Đối tượng cha của bảng điểm cao.
        [SerializeField] Text highScoreText;  // Vùng chữ chứa các dòng xếp hạng hoặc lời mời chơi thử.

        Button[] menuButtons;  // Các nút của menu chính cần khóa khi bảng phụ đang mở.
        GameObject previousSelection;  // Nút được EventSystem chọn ngay trước khi mở bảng.

        // GetComponentsInChildren mặc định bỏ qua các đối tượng con đang tắt. Ẩn hai bảng trước để
        // danh sách menuButtons không chứa cả nút đóng bên trong từng bảng.
        void Awake()
        {
            instructions.SetActive(false);
            highScores.SetActive(false);
            menuButtons = GetComponentsInChildren<Button>();
        }

        // Chọn nút đầu để có thể điều hướng bằng bàn phím ngay khi menu hiện ra.
        void Start()
        {
            if (menuButtons.Length > 0) menuButtons[0].Select();
        }

        // Esc đóng bảng đang xem. Khi vào scene Game, GameManager mới xử lý phím này để tạm dừng.
        void Update()
        {
            // ?. trả về null khi không có bàn phím. Chỉ xử lý ở đúng khung người chơi vừa bấm Esc.
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (instructions != null && instructions.activeSelf) CloseInstructions();
            else if (highScores != null && highScores.activeSelf) CloseHighScores();
        }

        /// <summary>
        /// PlayButton gọi PlayGame qua On Click. Đưa timeScale về 1 rồi nạp Game theo
        /// tên trong danh sách scene của bản build. Ba phòng dùng chung scene Game.
        /// </summary>
        public void PlayGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Game");
        }

        // Các nút trong prefab chỉ cần liên kết với hàm không tham số.
        // OpenPanel và ClosePanel nhận đúng bảng tương ứng.
        public void ShowInstructions() => OpenPanel(instructions);
        public void CloseInstructions() => ClosePanel(instructions);
        public void CloseHighScores() => ClosePanel(highScores);
        public void QuitGame() => Application.Quit();

        /// <summary>Đọc bảng điểm mới nhất mỗi khi mở. Chỉ gán chuỗi đã ghép xong cho Text một lần.</summary>
        public void ShowHighScores()
        {
            var entries = SaveSystem.Load();  // Đọc các mục đã lưu gồm điểm, cấp và ngày chơi.
            var sb = new StringBuilder();  // Tích lũy từng dòng để tránh tạo lại cả chuỗi sau mỗi phép nối.
            if (entries.Count == 0)
            {
                sb.Append("Chưa có điểm nào.\nChơi một ván thử xem!");
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    // Chỉ thêm xuống dòng từ mục thứ hai. Chỉ số i bắt đầu ở 0 nên hạng hiển thị là i + 1.
                    // N0 định dạng số có phân cách hàng nghìn và không có phần thập phân.
                    if (i > 0) sb.Append('\n');
                    sb.Append($"#{i + 1}   {entries[i].score:N0} điểm   ·   Cấp {entries[i].level}   ·   {entries[i].date}");
                }
            }
            highScoreText.text = sb.ToString();
            OpenPanel(highScores);
        }

        // Nhớ nút đang chọn trước khi khóa tương tác với menu phía sau. Sau khi bật bảng,
        // chuyển lựa chọn sang nút trong bảng để người dùng bàn phím đóng được ngay.
        void OpenPanel(GameObject panel)
        {
            var events = EventSystem.current;
            previousSelection = events != null ? events.currentSelectedGameObject : null;
            foreach (var button in menuButtons) button.interactable = false;
            panel.SetActive(true);
            PanelEntrance.Play(panel);
            var closeButton = panel.GetComponentInChildren<Button>();
            if (closeButton != null) closeButton.Select();
        }

        // Trả lựa chọn cho nút cũ để người dùng bàn phím tiếp tục điều hướng từ vị trí trước đó.
        void ClosePanel(GameObject panel)
        {
            panel.SetActive(false);
            foreach (var button in menuButtons) button.interactable = true;
            if (EventSystem.current != null && previousSelection != null)
                EventSystem.current.SetSelectedGameObject(previousSelection);
        }
    }
}
