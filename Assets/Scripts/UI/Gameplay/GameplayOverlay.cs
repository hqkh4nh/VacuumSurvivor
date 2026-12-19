using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Điều khiển các thành phần trên HUD liên quan tới tạm dừng và chỉ đường đến đế sạc.
    /// Nút và phím Esc cùng thay đổi trạng thái trận.
    /// LateUpdate đọc trạng thái đó để hiển thị một bảng duy nhất.
    /// </summary>
    public sealed class GameplayOverlay : MonoBehaviour
    {
        // Khóa cố định để lần mở sau đọc đúng âm lượng đã lưu.
        // PlayerPrefs lưu tùy chọn riêng với bảng điểm JSON.
        const string VolumeKey = "VacuumSurvivor.MasterVolume";

        [SerializeField] GameObject pause;  // Đối tượng cha của toàn bộ lớp tạm dừng.
        [SerializeField] RectTransform pauseCard;  // Khung bên trong cần chạy hiệu ứng và quản lý lựa chọn.
        [SerializeField] Button resume;  // Nút được chọn mặc định khi vừa mở pause.
        [SerializeField] Slider volume;  // Thanh trượt gửi giá trị từ 0 đến 1 qua On Value Changed.
        [SerializeField] Text volumeValue;  // Nhãn phần trăm bên cạnh thanh trượt.
        [SerializeField] Text pauseSummaryText;  // Dòng tóm tắt phòng, thời gian, cấp và pin.
        [SerializeField] Button pauseHudButton;  // Nút mở pause trực tiếp từ HUD.
        [SerializeField] RectTransform marker;  // Cụm chỉ báo được đặt ở mép Canvas.
        [SerializeField] RectTransform arrow;  // Mũi tên xoay về phía đế sạc.
        [SerializeField] Image dockIcon;  // Hình của đế đang được chỉ tới.

        RectTransform hud;  // Khung tham chiếu để đổi tọa độ camera sang đơn vị Canvas.
        DockSpawner docks;  // Nơi tra đế đang hoạt động. Đế có thể hết hạn hoặc đổi vị trí.
        Camera worldCamera;  // Camera nhìn thế giới, dùng để đổi tọa độ của đế.
        string currentRoom = "Phòng khách";  // Dùng tên phòng đầu cho tới khi nhận LevelChanged.

        // Tìm các thành phần dùng lại mỗi khung hình, ẩn hai lớp phụ khi chưa cần hiển thị.
        void Awake()
        {
            hud = (RectTransform)transform;
            worldCamera = Camera.main;
            docks = FindAnyObjectByType<DockSpawner>();
            pause.SetActive(false);
            marker.gameObject.SetActive(false);
            // Nếu chưa lưu âm lượng, dùng 1 (100%).
            // SetValueWithoutNotify cập nhật vị trí nút trượt mà không gọi lại SetVolume.
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            volume.SetValueWithoutNotify(AudioListener.volume);
            UpdateVolumeLabel();
            // Chỉ nối nút bằng code nếu prefab chưa gắn hành động, tránh một lần bấm vừa dừng vừa tiếp tục.
            if (pauseHudButton != null && pauseHudButton.onClick.GetPersistentEventCount() == 0)
                pauseHudButton.onClick.AddListener(TogglePause);
        }

        // Phòng được đổi trong cùng scene, nên lưu tên mới từ sự kiện để lần mở pause tiếp theo hiển thị đúng.
        void OnEnable() => GameEvents.LevelChanged += OnLevelChanged;
        void OnDisable() => GameEvents.LevelChanged -= OnLevelChanged;
        void OnLevelChanged(int index, string roomName) => currentRoom = roomName;

        // Nút trên HUD gọi hàm này. Phím Esc được GameManager.Update xử lý riêng.
        // Cả hai cùng gọi GameManager.TogglePause, rồi LateUpdate đọc trạng thái để hiển thị.
        public void TogglePause()
        {
            var game = GameManager.Instance;
            if (game != null) game.TogglePause();
        }

        // Chỉ tiếp tục khi thực sự ở Paused.
        // Nếu đang chơi thì không gọi TogglePause để tránh vô tình dừng lại.
        public void Resume()
        {
            var game = GameManager.Instance;
            if (game != null && game.Current == GameManager.State.Paused) game.TogglePause();
        }

        // Lưu tùy chọn trước khi tải lại scene vì HUD hiện tại sắp bị hủy.
        public void RestartRun()
        {
            PlayerPrefs.Save();
            GameManager.Restart();
        }

        /// <summary>
        /// Slider truyền value dưới dạng tỉ lệ.
        /// Áp dụng ngay cho âm thanh toàn game và cập nhật tùy chọn trong PlayerPrefs.
        /// </summary>
        public void SetVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            // SetFloat thay đổi giá trị đang giữ. Save được gọi khi đóng pause, chơi lại hoặc về menu.
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            if (volume != null) volume.SetValueWithoutNotify(AudioListener.volume);
            UpdateVolumeLabel();
        }

        // Ví dụ giá trị thật 0,4 tương ứng 40% trên màn hình. Chỉ làm tròn chữ hiển thị.
        void UpdateVolumeLabel()
        {
            if (volumeValue != null)
                volumeValue.text = $"{Mathf.RoundToInt(AudioListener.volume * 100f)}%";
        }

        // Bảng tạm dừng dùng thời gian của phòng đang chơi. Màn kết quả dùng tổng thời gian từ RunTracker.
        void UpdatePauseSummary()
        {
            if (pauseSummaryText == null) return;
            var game = GameManager.Instance;
            int sec = game != null ? Mathf.Max(0, (int)game.Elapsed) : 0;
            var stats = game != null && game.Player != null ? game.Player.GetComponent<PlayerStats>() : null;
            // Nếu chưa có PlayerStats, dùng cấp 1 và pin 100%.
            // Khi có dữ liệu, gọi chung HUD.DisplayPercent để số ở hai nơi luôn làm tròn giống nhau.
            int level = stats != null ? stats.Level : 1;
            int bat = stats != null ? HUD.DisplayPercent(stats.Battery, stats.MaxBattery) : 100;
            pauseSummaryText.text = $"{currentRoom}   ·   {sec / 60:00}:{sec % 60:00}   ·   Cấp {level}   ·   Pin {bat}%";
        }

        // timeScale là trạng thái chung giữa các scene, cần trả về 1 khi rời trận đang tạm dừng.
        public void ReturnToMenu()
        {
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        // Đọc trạng thái sau Update để phản ánh cả phím Esc và nút trên HUD.
        // Chỉ chạy hiệu ứng khi vừa mở bảng.
        void LateUpdate()
        {
            var game = GameManager.Instance;
            // Bảng chọn thẻ cũng dừng thời gian nhưng Current vẫn là Playing.
            // Kiểm tra Paused giúp phân biệt hai bảng.
            bool paused = game != null && game.Current == GameManager.State.Paused;
            if (pause.activeSelf != paused)
            {
                pause.SetActive(paused);
                if (paused)
                {
                    UpdatePauseSummary();
                    PanelEntrance.Play(pauseCard.gameObject);
                    resume.Select();
                }
                else
                {
                    // Chỉ bỏ lựa chọn của EventSystem khi nút đang được chọn nằm trong bảng sắp ẩn.
                    if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                        EventSystem.current.currentSelectedGameObject.transform.IsChildOf(pauseCard))
                        EventSystem.current.SetSelectedGameObject(null);
                    PlayerPrefs.Save();
                }
            }

            // Nút mở pause chỉ cần hiện khi đang chơi.
            // So activeSelf với trạng thái mong muốn để tránh gọi SetActive lặp lại mỗi khung.
            if (pauseHudButton != null)
            {
                bool showPauseBtn = game != null && game.Current == GameManager.State.Playing;
                if (pauseHudButton.gameObject.activeSelf != showPauseBtn)
                    pauseHudButton.gameObject.SetActive(showPauseBtn);
            }

            // Lấy lại đế hiện tại vì đế cũ có thể đã trả về pool.
            // Ẩn chỉ báo cả khi đang chọn thẻ (timeScale = 0).
            Transform dock = docks != null ? docks.ActiveDock : null;
            bool canShow = game != null && game.Current == GameManager.State.Playing && Time.timeScale > 0f &&
                dock != null && worldCamera != null;
            if (canShow) canShow = PlaceMarker(dock);
            if (marker.gameObject.activeSelf != canShow) marker.gameObject.SetActive(canShow);
        }

        /// <summary>
        /// Trả true nếu đế nằm ngoài màn hình và đã đặt được chỉ báo. Tọa độ viewport chạy từ (0, 0)
        /// ở góc dưới trái tới (1, 1) ở góc trên phải.
        /// </summary>
        bool PlaceMarker(Transform dock)
        {
            // WorldToViewportPoint đổi vị trí đế từ tọa độ thế giới sang tỉ lệ trong khung camera.
            // Khi cả X và Y đều nằm từ 0 đến 1, người chơi đã thấy vị trí đế nên không cần mũi tên.
            var view = worldCamera.WorldToViewportPoint(dock.position);
            if (view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f) return false;

            // Trừ 0,5 trên mỗi trục để đổi gốc về tâm HUD.
            // Nhân với chiều rộng và cao của Canvas để giữ đúng hướng.
            // Chừa lề ngang 95 và dọc 100 để biểu tượng nằm trọn trong khung.
            // Giữ mỗi thành phần edge ít nhất là 1 để tránh chia cho 0.
            Vector2 direction = Vector2.Scale((Vector2)view - Vector2.one * 0.5f, hud.rect.size);
            Vector2 edge = Vector2.Max(hud.rect.size * 0.5f - new Vector2(95f, 100f), Vector2.one);
            // Lấy tỉ lệ lớn hơn để điểm chạm một cạnh mà không vượt cạnh kia.
            // Chia cả hai trục cho cùng scale giữ nguyên hướng.
            // Ví dụ HUD 1280 × 720, đế ở xa bên phải và ngang tầm
            // tâm màn hình thì marker cách tâm 640 − 95 = 545.
            float scale = Mathf.Max(Mathf.Abs(direction.x) / edge.x, Mathf.Abs(direction.y) / edge.y);
            marker.anchoredPosition = direction / scale;
            // tip có độ dài 1 nên nhân 40 sẽ giữ mũi tên cách tâm biểu tượng cùng một khoảng ở mọi hướng.
            Vector2 tip = direction.normalized;
            arrow.anchoredPosition = tip * 40f;
            // Atan2 trả góc theo radian tính từ trục X.
            // Đổi sang độ rồi trừ 90 vì hình mũi tên ban đầu hướng lên.
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg - 90f);
            if (dock.TryGetComponent<SpriteRenderer>(out var renderer))
                dockIcon.sprite = renderer.sprite;
            return true;
        }
    }
}
