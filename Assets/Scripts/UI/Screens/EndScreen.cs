using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Shown on win or loss: the outcome message, this run's stats and score, and buttons to play
    /// again or return to the main menu.
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] RectTransform panel;
        [SerializeField] Text message;
        [SerializeField] Text subtitle;
        [SerializeField] Text score;
        [SerializeField] Text durationValue;
        [SerializeField] Text killsValue;
        [SerializeField] Text dustValue;
        [SerializeField] Text levelValue;
        [SerializeField] Text bonus;
        [SerializeField] Button playAgain;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            GameEvents.Won += OnWon;
            GameEvents.Lost += OnLost;
        }

        void OnDisable()
        {
            GameEvents.Won -= OnWon;
            GameEvents.Lost -= OnLost;
        }

        void OnWon() => Show(true);
        void OnLost() => Show(false);

        void Show(bool won)
        {
            message.text = won ? "NHÀ SẠCH BONG!" : "DỌN DẸP CHƯA XONG";
            message.color = won ? new Color(1f, 0.95f, 0.79f) : new Color(1f, 0.77f, 0.67f);
            subtitle.text = won
                ? "Mọi căn phòng đã sạch. Robot hoàn thành nhiệm vụ!"
                : "Chủ nhà đã về! Cùng robot thử lại một lượt nữa nhé.";

            var tracker = RunTracker.Instance;
            var result = tracker != null ? tracker.Last : default;
            score.text = result.Score(won).ToString("N0");
            durationValue.text = $"{result.seconds / 60:00}:{result.seconds % 60:00}";
            killsValue.text = result.kills.ToString("N0");
            dustValue.text = $"{result.dust * 12:N0} g";
            levelValue.text = (tracker != null ? tracker.Level : 1).ToString();
            bonus.text = won
                ? "Đã bao gồm +5.000 điểm thưởng hoàn thành"
                : "Mỗi lượt chơi là một cơ hội làm tốt hơn.";

            root.SetActive(true);
            transform.SetAsLastSibling();
            PanelEntrance.Play(panel.gameObject, 0.28f);
            playAgain.Select();
        }

        public void PlayAgain() => GameManager.Restart();

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
