using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Điều khiển Canvas menu chính. Các nút trong prefab gọi những hàm public bên dưới qua sự kiện On Click.
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] GameObject instructions;
        [SerializeField] GameObject highScores;
        [SerializeField] Text highScoreText;

        Button[] menuButtons;
        GameObject previousSelection;

        // Ẩn hai bảng phụ trước khi lấy danh sách nút để chỉ thu các nút đang hoạt động của menu chính.
        void Awake()
        {
            instructions.SetActive(false);
            highScores.SetActive(false);
            menuButtons = GetComponentsInChildren<Button>();
        }

        void Start()
        {
            if (menuButtons.Length > 0) menuButtons[0].Select();
        }

        // Esc đóng bảng đang xem. Khi vào scene Game, GameManager mới xử lý phím này để tạm dừng.
        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (instructions != null && instructions.activeSelf) CloseInstructions();
            else if (highScores != null && highScores.activeSelf) CloseHighScores();
        }

        // Khôi phục tốc độ thời gian vì timeScale của Unity được giữ khi chuyển scene.
        public void PlayGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Game");
        }

        public void ShowInstructions() => OpenPanel(instructions);
        public void CloseInstructions() => ClosePanel(instructions);
        public void CloseHighScores() => ClosePanel(highScores);
        public void QuitGame() => Application.Quit();

        // Đọc lại bảng mỗi khi mở để thấy điểm mới. StringBuilder ghép các dòng trước khi gán vào Text một lần.
        public void ShowHighScores()
        {
            var entries = SaveSystem.Load();
            var sb = new StringBuilder();
            if (entries.Count == 0)
            {
                sb.Append("Chưa có điểm nào.\nChơi một ván thử xem!");
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (i > 0) sb.Append('\n');
                    sb.Append($"#{i + 1}   {entries[i].score:N0} điểm   ·   Cấp {entries[i].level}   ·   {entries[i].date}");
                }
            }
            highScoreText.text = sb.ToString();
            OpenPanel(highScores);
        }

        // Nhớ nút đang chọn rồi khóa các nút phía sau, tránh thao tác nhầm khi bảng phụ mở.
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
