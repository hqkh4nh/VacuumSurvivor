using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Màn thắng và thua dùng chung một prefab. GameManager báo kết quả sau khi RunTracker đã chốt số liệu.
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Text message;
        [SerializeField] Text subtitle;
        [SerializeField] Image emblemImage;
        [SerializeField] Sprite winEmblem;
        [SerializeField] Sprite loseEmblem;
        [SerializeField] Image headerAccent;
        [SerializeField] GameObject newRecordBadge;
        [SerializeField] Text statTime;
        [SerializeField] Text statKills;
        [SerializeField] Text statDust;
        [SerializeField] Text statLevel;
        [SerializeField] Text statScore;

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

        void OnWon() => Show("NHÀ SẠCH BONG!", "6 giờ sáng. Chủ vừa thức dậy. May mà mình dọn xong kịp.", UITheme.Teal, true);
        void OnLost() => Show("HẾT PIN RỒI!", "Sáng ra, chủ thấy mình nằm giữa đống rác.", UITheme.Warning, false);

        // Dùng chung bố cục, thay tiêu đề, màu, biểu tượng và nội dung theo kết quả được truyền vào.
        void Show(string title, string sub, Color color, bool won)
        {
            if (message != null)
            {
                message.text = title;
                message.color = color;
            }
            if (subtitle != null) subtitle.text = sub;
            if (headerAccent != null) headerAccent.color = color;
            if (emblemImage != null)
            {
                Sprite chosen = won ? winEmblem : loseEmblem;
                emblemImage.sprite = chosen;
                emblemImage.enabled = chosen != null;
            }

            root.SetActive(true);
            if (won && root.TryGetComponent<Image>(out var shade))
                StartCoroutine(Sunrise(shade));
            PopulateStats(won);
            PanelEntrance.Play(root, 0.28f);
            root.GetComponentInChildren<Button>()?.Select();
        }

        // Khi thắng, mỗi khung hình pha thêm màu bình minh. Dùng thời gian thực vì trận đã dừng.
        static System.Collections.IEnumerator Sunrise(Image shade)
        {
            Color night = shade.color;
            Color dawn = new Color(1f, 0.78f, 0.53f, 0.54f);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
            {
                shade.color = Color.Lerp(night, dawn, t);
                yield return null;
            }
            shade.color = dawn;
        }

        // Lấy dữ liệu cuối lượt từ Last để không phụ thuộc đồng hồ phòng hoặc robot còn hoạt động hay không.
        void PopulateStats(bool won)
        {
            var t = RunTracker.Instance;
            if (t == null)
            {
                if (newRecordBadge != null) newRecordBadge.SetActive(false);
                return;
            }

            var s = t.Last;
            int score = s.Score(won);
            int sec = Mathf.Max(0, s.seconds);
            // Chia nguyên cho 60 lấy phút, chia dư lấy giây. Định dạng 00 luôn hiển thị hai chữ số.
            if (statTime != null) statTime.text = $"{sec / 60:00}:{sec % 60:00}";
            if (statKills != null) statKills.text = s.kills.ToString();
            // Mỗi đơn vị bụi hiển thị thành 12 g. Khi tính điểm, RunStats.Score dùng số đơn vị bụi ban đầu.
            if (statDust != null) statDust.text = $"{s.dust * 12} g";
            if (statLevel != null) statLevel.text = $"Cấp {t.Level}";
            if (statScore != null) statScore.text = score.ToString("N0");

            if (newRecordBadge != null)
            {
                var top = SaveSystem.Load();
                // Điểm mới đã được lưu. Muốn có huy hiệu, điểm phải dương, đứng đầu và cao hơn hạng nhì nếu có.
                // Nhờ vậy, bằng kỷ lục cũ không làm hiện huy hiệu lần nữa.
                bool isRecord = score > 0 && top.Count > 0 && score >= top[0].score && (top.Count == 1 || score > top[1].score);
                newRecordBadge.SetActive(isRecord);
            }
        }

        public void PlayAgain() => GameManager.Restart();

        // Khôi phục thời gian trước khi tải menu vì màn kết quả đang giữ timeScale bằng 0.
        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
