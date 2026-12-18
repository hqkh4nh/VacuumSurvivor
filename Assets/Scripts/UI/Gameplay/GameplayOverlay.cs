using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    // Quản lý bảng tạm dừng, âm lượng và mũi tên dẫn tới đế sạc. GameManager vẫn quyết định trạng thái trận.
    public sealed class GameplayOverlay : MonoBehaviour
    {
        const string VolumeKey = "VacuumSurvivor.MasterVolume";

        [SerializeField] GameObject pause;
        [SerializeField] RectTransform pauseCard;
        [SerializeField] Button resume;
        [SerializeField] Slider volume;
        [SerializeField] Text volumeValue;
        [SerializeField] Text pauseSummaryText;
        [SerializeField] Button pauseHudButton;
        [SerializeField] RectTransform marker;
        [SerializeField] RectTransform arrow;
        [SerializeField] Image dockIcon;

        RectTransform hud;
        DockSpawner docks;
        Camera worldCamera;
        string currentRoom = "Phòng khách";

        void Awake()
        {
            hud = (RectTransform)transform;
            worldCamera = Camera.main;
            docks = FindAnyObjectByType<DockSpawner>();
            pause.SetActive(false);
            marker.gameObject.SetActive(false);
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            volume.SetValueWithoutNotify(AudioListener.volume);
            UpdateVolumeLabel();
            // Chỉ nối nút bằng code nếu prefab chưa gắn hành động, tránh một lần bấm vừa dừng vừa tiếp tục.
            if (pauseHudButton != null && pauseHudButton.onClick.GetPersistentEventCount() == 0)
                pauseHudButton.onClick.AddListener(TogglePause);
        }

        void OnEnable() => GameEvents.LevelChanged += OnLevelChanged;
        void OnDisable() => GameEvents.LevelChanged -= OnLevelChanged;
        void OnLevelChanged(int index, string roomName) => currentRoom = roomName;

        public void TogglePause()
        {
            var game = GameManager.Instance;
            if (game != null) game.TogglePause();
        }

        public void Resume()
        {
            var game = GameManager.Instance;
            if (game != null && game.Current == GameManager.State.Paused) game.TogglePause();
        }

        public void RestartRun()
        {
            PlayerPrefs.Save();
            GameManager.Restart();
        }

        // AudioListener nhận tỉ lệ từ 0 đến 1. Cập nhật thanh trượt mà không phát sự kiện ngược về SetVolume.
        public void SetVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            if (volume != null) volume.SetValueWithoutNotify(AudioListener.volume);
            UpdateVolumeLabel();
        }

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
            int level = stats != null ? stats.Level : 1;
            int bat = stats != null ? HUD.DisplayPercent(stats.Battery, stats.MaxBattery) : 100;
            pauseSummaryText.text = $"{currentRoom}   ·   {sec / 60:00}:{sec % 60:00}   ·   Cấp {level}   ·   Pin {bat}%";
        }

        public void ReturnToMenu()
        {
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        // Đọc trạng thái sau Update để phản ánh cả phím Esc và nút trên HUD. Chỉ chạy hiệu ứng khi vừa mở bảng.
        void LateUpdate()
        {
            var game = GameManager.Instance;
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
                    if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                        EventSystem.current.currentSelectedGameObject.transform.IsChildOf(pauseCard))
                        EventSystem.current.SetSelectedGameObject(null);
                    PlayerPrefs.Save();
                }
            }

            if (pauseHudButton != null)
            {
                bool showPauseBtn = game != null && game.Current == GameManager.State.Playing;
                if (pauseHudButton.gameObject.activeSelf != showPauseBtn)
                    pauseHudButton.gameObject.SetActive(showPauseBtn);
            }

            Transform dock = docks != null ? docks.ActiveDock : null;
            bool canShow = game != null && game.Current == GameManager.State.Playing && Time.timeScale > 0f &&
                dock != null && worldCamera != null;
            if (canShow) canShow = PlaceMarker(dock);
            if (marker.gameObject.activeSelf != canShow) marker.gameObject.SetActive(canShow);
        }

        // Đổi vị trí đế sang tọa độ màn hình chuẩn hóa. Nếu cả hai trục đều trong khoảng 0 đến 1 thì đã thấy đế.
        bool PlaceMarker(Transform dock)
        {
            var view = worldCamera.WorldToViewportPoint(dock.position);
            if (view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f) return false;

            // Lấy hướng từ tâm HUD đến đế. Chừa lề ngang 95 và dọc 100 theo đơn vị Canvas để biểu tượng không bị cắt.
            Vector2 direction = Vector2.Scale((Vector2)view - Vector2.one * 0.5f, hud.rect.size);
            Vector2 edge = Vector2.Max(hud.rect.size * 0.5f - new Vector2(95f, 100f), Vector2.one);
            // Chia hai tọa độ cho cùng một hệ số để giữ hướng và đưa điểm đến đúng cạnh khung giới hạn.
            float scale = Mathf.Max(Mathf.Abs(direction.x) / edge.x, Mathf.Abs(direction.y) / edge.y);
            marker.anchoredPosition = direction / scale;
            Vector2 tip = direction.normalized;
            arrow.anchoredPosition = tip * 40f;
            // Atan2 đo từ trục X. Trừ 90 độ vì hình mũi tên gốc hướng lên.
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg - 90f);
            if (dock.TryGetComponent<SpriteRenderer>(out var renderer))
                dockIcon.sprite = renderer.sprite;
            return true;
        }
    }
}
