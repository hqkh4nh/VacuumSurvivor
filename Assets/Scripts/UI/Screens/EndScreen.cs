using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Màn thắng và thua chia sẻ cùng bố cục. GameManager phát kết quả sau khi RunTracker đã chốt số liệu.
    /// </summary>
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] GameObject root;  // Chỉ ẩn phần hình của bảng để script vẫn nghe sự kiện.
        [SerializeField] Text message;  // Tiêu đề phụ thuộc kết quả của lượt chơi.
        [SerializeField] Text subtitle;  // Lời kết câu chuyện tương ứng thắng hoặc thua.
        [SerializeField] Image emblemImage;  // Vị trí vẽ huy hiệu ở đầu bảng.
        [SerializeField] Sprite winEmblem;  // Sprite dùng khi dọn xong nhà.
        [SerializeField] Sprite loseEmblem;  // Sprite dùng khi cạn pin.
        [SerializeField] Image headerAccent;  // Vạch màu nhấn cùng màu với tiêu đề.
        [SerializeField] GameObject newRecordBadge;  // Nhãn kỷ lục chỉ bật khi đủ điều kiện ở PopulateStats.
        [SerializeField] Text statTime;  // Thời gian cả lượt hiển thị theo phút và giây.
        [SerializeField] Text statKills;  // Số địch bị hạ trong cả lượt.
        [SerializeField] Text statDust;  // Khối lượng bụi quy ra gam để hiển thị.
        [SerializeField] Text statLevel;  // Cấp robot lúc kết thúc, độc lập với chỉ số phòng.
        [SerializeField] Text statScore;  // Tổng điểm đã tính cả phần thưởng nếu thắng.

        void Awake() => root.SetActive(false);

        // Won và Lost là sự kiện dùng chung. Đăng ký khi component hoạt động, hủy khi bị tắt
        // để sau khi tải lại scene, bảng cũ không còn nhận thông báo.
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

        // Hai hàm nhận sự kiện chỉ chọn nội dung.
        // Tham số cuối truyền kết quả thắng/thua cho cả hiệu ứng và điểm.
        void OnWon() => Show("NHÀ SẠCH BONG!", "6 giờ sáng. Chủ vừa thức dậy. May mà mình dọn xong kịp.", UITheme.Teal, true);
        void OnLost() => Show("HẾT PIN RỒI!", "Sáng ra, chủ thấy mình nằm giữa đống rác.", UITheme.Warning, false);

        // title và sub là hai dòng chữ, color áp dụng cho tiêu
        // đề và vạch nhấn, won chọn nhánh thắng hoặc thua.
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
                // Chỉ dùng một Image. Nếu thiếu ảnh cho kết quả này, tắt Image để tránh hiện ô trắng.
                Sprite chosen = won ? winEmblem : loseEmblem;
                emblemImage.sprite = chosen;
                emblemImage.enabled = chosen != null;
            }

            // Bật bảng trước khi tìm nút con đang hoạt động.
            // Chọn nút đầu để có thể thao tác ngay bằng bàn phím.
            root.SetActive(true);
            // Chỉ khi thắng mới chuyển nền sang màu bình minh. out var shade nhận Image của root nếu tìm thấy.
            if (won && root.TryGetComponent<Image>(out var shade))
                StartCoroutine(Sunrise(shade));
            PopulateStats(won);
            // Cả thắng và thua đều mở bảng trong 0,28 giây.
            // Hiệu ứng nền chiến thắng chạy song song và lâu hơn.
            PanelEntrance.Play(root, 0.28f);
            root.GetComponentInChildren<Button>()?.Select();
        }

        // Coroutine đổi nền từ màu hiện tại sang sắc bình minh trong 1,2 giây thực dù timeScale đang bằng 0.
        static System.Collections.IEnumerator Sunrise(Image shade)
        {
            Color night = shade.color;  // Giữ màu ban đầu cố định làm mốc nội suy.
            Color dawn = new Color(1f, 0.78f, 0.53f, 0.54f);  // Ba kênh màu và độ đục 54% để vẫn thấy cảnh phía sau.
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
            {
                shade.color = Color.Lerp(night, dawn, t);
                yield return null;  // Tạm nhường đến khung hình sau thay vì hoàn thành toàn bộ hiệu ứng một lần.
            }
            // Gán đúng màu cuối vì bước thời gian có thể đưa t vượt 1 mà không đi qua đúng 1.
            shade.color = dawn;
        }

        // Đọc thống kê đã chốt từ RunTracker.
        // Nếu mở thử riêng prefab khi chưa có dữ liệu thì ẩn huy hiệu kỷ lục.
        void PopulateStats(bool won)
        {
            var t = RunTracker.Instance;
            if (t == null)
            {
                if (newRecordBadge != null) newRecordBadge.SetActive(false);
                return;
            }

            var s = t.Last;  // Last chứa bụi, số quái và giây tích lũy qua mọi phòng.
            int score = s.Score(won);  // RunStats.Score tính bụi × 10 + số địch × 5 + giây × 2, thắng cộng 5.000.
            int sec = Mathf.Max(0, s.seconds);
            // Chia nguyên cho 60 lấy phút, chia dư lấy giây. Ví dụ 123 giây thành 02:03 nhờ định dạng 00.
            if (statTime != null) statTime.text = $"{sec / 60:00}:{sec % 60:00}";
            if (statKills != null) statKills.text = s.kills.ToString();
            // Mỗi đơn vị bụi hiển thị thành 12 g. Ví dụ 34 bụi hiện 408 g, còn Score vẫn dùng giá trị gốc 34.
            if (statDust != null) statDust.text = $"{s.dust * 12} g";
            if (statLevel != null) statLevel.text = $"Cấp {t.Level}";
            if (statScore != null) statScore.text = score.ToString("N0");

            if (newRecordBadge != null)
            {
                var top = SaveSystem.Load();  // Bảng điểm lưu trên máy được xếp từ cao xuống thấp.
                // Khi chơi thường, bảng top đã gồm điểm vừa lưu.
                // Muốn có huy hiệu, điểm phải dương, đứng đầu và
                // cao hơn hạng nhì nếu có. Kiểm tra hạng nhì để loại trường hợp bằng kỷ lục cũ.
                // Lượt đã dùng phím demo vẫn hiển thị thống kê nhưng
                // không nhận huy hiệu, kể cả khi điểm vượt bảng cũ.
                bool demo = GameManager.Instance != null && GameManager.Instance.UsedDemoShortcuts;
                bool isRecord = !demo && score > 0 && top.Count > 0 && score >= top[0].score && (top.Count == 1 || score > top[1].score);
                newRecordBadge.SetActive(isRecord);
            }
        }

        // Chơi lại tải lại scene hiện tại. Nút về menu bên dưới chuyển hẳn sang MainMenu.
        public void PlayAgain() => GameManager.Restart();

        // Khôi phục thời gian trước khi tải menu vì màn kết quả đang giữ timeScale bằng 0.
        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
