using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace VacuumSurvivor
{
    /// Cấu hình một phòng. GameManager dùng cùng chỉ số để chọn bản đồ bên RoomBounds.
    [System.Serializable]
    public class LevelConfig
    {
        public string name = "Phòng khách";
        public WaveData waves;
        public GameObject bossPrefab;
        public float duration = 180f;  // Số giây sinh tồn trước khi gọi boss, có thể chỉnh riêng từng phòng.
    }

    /// Điều phối một lượt chơi trong scene Game. Đọc theo thứ tự Awake → Start → Update → BossDefeated.
    public class GameManager : MonoBehaviour
    {
        public enum State { Playing, Paused, Won, Lost, Transition }  // Transition là lúc chuyển phòng, khác Paused do người chơi chủ động dừng.

        public static GameManager Instance { get; private set; }  // static dùng chung một tham chiếu. private set giới hạn quyền gán trong lớp.

        // Cho phép chạy riêng component trong scene thử nghiệm chưa có GameManager.
        public static bool IsPlaying => Instance == null || Instance.Current == State.Playing;

        // Bảng nâng cấp vẫn để Playing nhưng đặt timeScale = 0 nên phải kiểm tra cả hai điều kiện.
        public static bool AcceptsPlayerInput => IsPlaying && Time.timeScale > 0f;

        public State Current { get; private set; } = State.Playing;
        public float Elapsed { get; private set; }  // Giây đã chơi ở phòng hiện tại. RunTracker đếm thời gian của cả lượt.

        bool bossPhase;
        public bool BossPhase => bossPhase;

        [SerializeField] float sliceDuration = 180f;  // ApplyLevel ghi đè bằng duration của phòng mỗi khi vào phòng.
        public float SliceDuration { get => sliceDuration; set => sliceDuration = value; }

        [SerializeField] LevelConfig[] levels;
        public void Configure(LevelConfig[] campaignLevels) => levels = campaignLevels;

        const float TransitionDuration = 2f;  // Thời gian thực (giây) hiển thị thông báo chuyển phòng khi game đang dừng.
        Campaign campaign;
        float transitionTimer;

        Transform player;
        public Transform Player  // Lưu Transform tìm được để các lần đọc sau khỏi tìm lại trong scene.
        {
            get
            {
                if (player == null)
                {
                    var pc = FindAnyObjectByType<PlayerController>();
                    if (pc != null) player = pc.transform;
                }
                return player;
            }
            set => player = value;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }  // Giữ lại manager đầu tiên nếu scene có hai bản.
            Instance = this;  // Awake lưu chính đối tượng này để lớp khác có thể đọc GameManager.Instance.
            Time.timeScale = 1f;  // Xóa trạng thái dừng còn sót từ lượt trước.
            SetupCollisionMatrix();
        }

        void Start()
        {
            if (levels != null && levels.Length > 0)  // Start chỉ tạo chiến dịch nếu scene đã gán danh sách phòng.
            {
                campaign = new Campaign(levels.Length);
                ApplyLevel(campaign.Index);  // Index bắt đầu từ 0.
            }
        }

        void Update()
        {
            // Đếm bằng thời gian thực vì khi chuyển phòng, timeScale = 0 khiến deltaTime bằng 0.
            if (Current == State.Transition)
            {
                transitionTimer -= Time.unscaledDeltaTime;
                if (transitionTimer <= 0f)
                {
                    Current = State.Playing;
                    Time.timeScale = 1f;
                }
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) TogglePause();
            if (Current != State.Playing) return;
            Elapsed += Time.deltaTime;  // Mỗi Update cộng số giây trôi qua kể từ khung hình trước.
            // Đặt sliceDuration = 1 khi đang chơi thì chỉ cần Elapsed đạt 1 giây để gọi boss.
            // Hết giờ chỉ bắt đầu trận đánh. Khi boss chết, BossDefeated mới quyết định kết quả.
            if (!bossPhase && SliceClock.IsCleared(Elapsed, sliceDuration))
            {
                bossPhase = true;  // Khóa lần gọi tiếp theo trước khi các hàm lắng nghe chạy.
                GameEvents.RaiseBossPhase();  // EnemySpawner tạo boss, Sfx chuyển nhạc.
            }
        }

        public void TogglePause()
        {
            if (Current == State.Paused)
            {
                Current = State.Playing;
                Time.timeScale = 1f;
            }
            else if (Current == State.Playing && Time.timeScale > 0f)  // Chặn mở pause chồng lên bảng nâng cấp.
            {
                Current = State.Paused;
                Time.timeScale = 0f;
            }
        }

        /// Campaign trả true khi đã tăng chỉ số phòng. Giữ nguyên robot và vũ khí, chỉ sạc lại pin.
        /// Nếu đang ở phòng cuối hoặc chơi riêng không có Campaign thì kết thúc bằng Win.
        public void BossDefeated()
        {
            if (Current != State.Playing) return;
            if (campaign == null || !campaign.BossDefeated())
            {
                Win();
                return;
            }
            bossPhase = false;  // Cho phép gọi boss của phòng kế tiếp.
            Elapsed = 0f;  // Đặt lại đồng hồ phòng, giữ nguyên thời gian cả lượt.
            var stats = Player != null ? Player.GetComponent<PlayerStats>() : null;
            if (stats != null) stats.RechargeFull();
            Current = State.Transition;
            transitionTimer = TransitionDuration;  // Update đếm ngược trong lúc hiện thông báo.
            Time.timeScale = 0f;
            ApplyLevel(campaign.Index);
        }

        void ApplyLevel(int index)
        {
            var cfg = levels[index];
            sliceDuration = cfg.duration;  // Dùng mốc của phòng vừa chọn cho SliceClock.

            var spawner = FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
            {
                spawner.Reconfigure(cfg.waves, cfg.bossPrefab);
                spawner.ClearLive();  // Dọn quái cũ mà không tính thêm mạng hạ gục.
            }

            var room = RoomBounds.Instance;
            if (room != null)
            {
                room.SelectLayout(index);
                if (Player != null && Player.TryGetComponent<Rigidbody2D>(out var body))
                {
                    body.position = room.ClearPosition(body.position, RoomBounds.RadiusOf(body.gameObject));  // Tránh đặt tâm robot trong đồ đạc mới.
                    body.linearVelocity = Vector2.zero;  // Xóa vận tốc của phòng cũ.
                }
                MoveToClearPositions(room, FindObjectsByType<Dust>());
                MoveToClearPositions(room, FindObjectsByType<PowerUp>());
                MoveToClearPositions(room, FindObjectsByType<ChargingDock>());
            }

            GameEvents.RaiseLevelChanged(index, cfg.name);  // Báo cho HUD và các bên lắng nghe sau khi đổi xong phòng.
        }

        // Sau khi đổi bản đồ, bụi, vật phẩm hoặc đế sạc cũ có thể nằm trong nội thất mới.
        static void MoveToClearPositions(RoomBounds room, Component[] items)
        {
            foreach (var item in items)
            {
                float radius = RoomBounds.RadiusOf(item.gameObject);
                item.transform.position = room.ClearPosition(item.transform.position, radius);
            }
        }

        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);  // Tải lại scene hiện tại để bắt đầu lượt mới.
        }

        public void Win()
        {
            if (Current != State.Playing) return;
            Current = State.Won;
            Time.timeScale = 0f;
            RunTracker.Instance?.FinishRun(true);  // Chốt điểm trước khi EndScreen nhận Won.
            GameEvents.RaiseWon();
        }

        public void Lose()
        {
            if (Current != State.Playing) return;
            Current = State.Lost;
            Time.timeScale = 0f;
            RunTracker.Instance?.FinishRun(false);  // Dùng cùng cách tính điểm nhưng bỏ thưởng thắng.
            GameEvents.RaiseLost();
        }

        // Bỏ va chạm giữa địch và vật phẩm. Robot vẫn có thể nhặt bụi qua trigger.
        static void SetupCollisionMatrix()
        {
            int enemy = LayerMask.NameToLayer("Enemy");
            int pickup = LayerMask.NameToLayer("Pickup");
            if (enemy >= 0 && pickup >= 0) Physics2D.IgnoreLayerCollision(pickup, enemy, true);
        }
    }
}
