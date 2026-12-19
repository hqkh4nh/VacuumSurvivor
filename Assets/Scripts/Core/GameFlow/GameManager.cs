using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace VacuumSurvivor
{
    /// <summary>
    /// Cấu hình của một phòng. [Serializable] cho phép Unity lưu các trường bên dưới trong danh sách levels
    /// của GameManager. Cùng một chỉ số dùng cho cả cấu hình và bố cục bên RoomBounds.
    /// </summary>
    [System.Serializable]
    public class LevelConfig
    {
        public string name = "Phòng khách";  // Tên gửi tới HUD và thông báo chuyển phòng.
        public WaveData waves;  // Các đợt quái thường, nhịp sinh và giới hạn số con còn sống.
        public GameObject bossPrefab;  // Prefab boss mà EnemySpawner tạo khi phòng hết giờ.
        public float duration = 180f;  // Số giây sinh tồn trước khi gọi boss, có thể chỉnh riêng từng phòng.
    }

    /// <summary>
    /// Điều phối một lượt trong scene Game. Awake thiết lập trạng thái, Start chọn phòng,
    /// Update theo dõi thời gian và BossDefeated xử lý kết quả từng phòng.
    /// Các trường [SerializeField] có thể chỉnh trong Inspector.
    /// Khi xem thông số thực trong scene, ưu tiên giá trị Unity đã lưu trên đối tượng.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // Playing là đang chơi, Paused là tạm dừng, Won và Lost kết thúc ván. Transition là lúc chuyển phòng.
        public enum State { Playing, Paused, Won, Lost, Transition }

        // static cho phép các lớp dùng chung GameManager.Instance.
        // private set chỉ cho lớp này gán lại tham chiếu.
        public static GameManager Instance { get; private set; }

        // Cho phép chạy riêng component trong scene thử nghiệm chưa có GameManager.
        public static bool IsPlaying => Instance == null || Instance.Current == State.Playing;

        // Bảng nâng cấp vẫn để Playing nhưng đặt timeScale = 0 nên phải kiểm tra cả hai điều kiện.
        public static bool AcceptsPlayerInput => IsPlaying && Time.timeScale > 0f;

        // Bắt đầu ở trạng thái chơi. Chỉ GameManager được đổi trạng thái.
        public State Current { get; private set; } = State.Playing;
        public float Elapsed { get; private set; }  // Giây đã chơi ở phòng hiện tại. RunTracker đếm thời gian của cả lượt.

        bool bossPhase;  // Đã phát lệnh gọi boss trong phòng này chưa.
        public bool BossPhase => bossPhase;  // HUD đọc cờ này để ngừng nhắc đếm ngược khi boss đã ra.

        // Tooltip hiển thị danh sách phím khi rê chuột trong Inspector.
        // Bật Enable Demo Mode trên GameManager để thử.
        [Tooltip("1: Lên cấp · 2: Đầy pin · 3: Bật/tắt bất tử\n4: Đến 02:00 · 5: Gọi boss · 6: Hạ boss")]
        [SerializeField] bool enableDemoMode;  // Cho phép nhận các phím số 1–6 khi còn điều khiển được robot.
        bool godMode;  // Nhớ lựa chọn bất tử của phím 3 trong lượt này.
        // PlayerStats đọc giá trị có hiệu lực để bỏ hao pin và sát thương.
        internal static bool GodMode => Instance != null && Instance.enableDemoMode && Instance.godMode;
        // RunTracker và EndScreen dùng cờ này để loại lượt demo khỏi kỷ lục.
        internal bool UsedDemoShortcuts { get; private set; }

        [SerializeField] float sliceDuration = 180f;  // ApplyLevel ghi đè bằng duration của phòng mỗi khi vào phòng.
        // Mốc gọi boss tính bằng giây trong phòng hiện tại.
        public float SliceDuration { get => sliceDuration; set => sliceDuration = value; }

        [SerializeField] LevelConfig[] levels;  // Các cấu hình theo đúng thứ tự layouts trong RoomBounds.
        // Công cụ VSBuild truyền danh sách khi dựng scene.
        public void Configure(LevelConfig[] campaignLevels) => levels = campaignLevels;

        const float TransitionDuration = 2f;  // Thời gian thực (giây) hiển thị thông báo chuyển phòng khi game đang dừng.
        Campaign campaign;  // Quản lý chỉ số phòng hiện tại và xác định phòng cuối.
        float transitionTimer;  // Số giây thực còn chờ trước khi trả quyền điều khiển.

        Transform player;  // Lưu kết quả tìm robot để các lần đọc sau dùng lại.
        // Có thể gán trực tiếp từ PlayerController.Awake.
        // Nếu thứ tự Awake thay đổi, getter tự tìm PlayerController khi cần.
        public Transform Player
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

        // Thiết lập trạng thái toàn cục trước khi Start chọn phòng. Trong cùng scene chỉ giữ một GameManager.
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }  // Hủy bản trùng, giữ lại bản đầu tiên.
            Instance = this;  // Awake lưu chính đối tượng này để lớp khác có thể đọc GameManager.Instance.
            Time.timeScale = 1f;  // Xóa trạng thái dừng còn sót từ lượt trước.
            SetupCollisionMatrix();
        }

        // Chỉ tạo Campaign khi đã gán cấu hình.
        // Index mặc định 0 ứng với phòng khách, 1 là phòng ngủ và 2 là bếp.
        void Start()
        {
            if (levels != null && levels.Length > 0)
            {
                campaign = new Campaign(levels.Length);
                ApplyLevel(campaign.Index);  // Index bắt đầu từ 0.
            }
        }

        // Ưu tiên kết thúc chuyển phòng rồi mới nhận phím.
        // Chỉ tăng đồng hồ và xét boss trong trạng thái Playing.
        void Update()
        {
            // Tắt chế độ demo giữa ván cũng gỡ bất tử. Vẫn giữ dấu đã dùng phím để bảo toàn bảng điểm.
            if (!enableDemoMode) godMode = false;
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
            // Xử lý Esc trước điều kiện Playing để có thể tiếp tục từ Paused.
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) TogglePause();
            if (Current != State.Playing) return;
            Elapsed += Time.deltaTime;  // Mỗi Update cộng số giây trôi qua kể từ khung hình trước.
            if (enableDemoMode && AcceptsPlayerInput && Keyboard.current != null)
                HandleDemoKeys(Keyboard.current);

            // SliceClock so sánh Elapsed với thời lượng lấy từ cấu hình phòng.
            // Ví dụ mốc 180 giây sẽ gọi boss ở 03:00.
            // Hết giờ chỉ bắt đầu trận đánh. Hạ boss mới quyết định đi tiếp hay thắng.
            if (!bossPhase && SliceClock.IsCleared(Elapsed, sliceDuration))
            {
                bossPhase = true;  // Khóa lần gọi tiếp theo trước khi các hàm lắng nghe chạy.
                GameEvents.RaiseBossPhase();  // EnemySpawner tạo boss, Sfx chuyển nhạc.
            }
        }

        // Xử lý tối đa một phím số trong một khung.
        // Thao tác không thực hiện được sẽ thoát sớm trước khi đánh dấu lượt đã dùng phím demo.
        void HandleDemoKeys(Keyboard keyboard)
        {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame)
            {
                if (Player == null || !Player.TryGetComponent<PlayerStats>(out var stats)) return;
                // Phím 1 thêm đúng lượng bụi còn thiếu để lên một cấp.
                // Phím 2 nạp đầy pin theo dung lượng hiện tại.
                if (keyboard.digit1Key.wasPressedThisFrame)
                    stats.AddDust(stats.DustForNext - stats.Dust);
                else
                    stats.RechargeFull();
            }
            // Phím 3 đảo trạng thái bất tử. Phím 4 nhảy tới phút thứ hai nếu chưa tới.
            // Phím 5 đưa đồng hồ tới ngưỡng gọi boss để Update dùng chung luồng xử lý bình thường.
            else if (keyboard.digit3Key.wasPressedThisFrame)
                godMode = !godMode;
            else if (keyboard.digit4Key.wasPressedThisFrame && !bossPhase && Elapsed < 120f)
                Elapsed = 120f;
            else if (keyboard.digit5Key.wasPressedThisFrame && !bossPhase)
                Elapsed = sliceDuration;
            else if (keyboard.digit6Key.wasPressedThisFrame && bossPhase)
            {
                var spawner = FindAnyObjectByType<EnemySpawner>();
                if (spawner == null || spawner.Boss == null) return;
                // Phím 6 có thể hạ boss cuối ngay trong TakeDamage.
                // Cần đánh dấu trước vì FinishRun có thể lưu điểm ngay trong lời gọi này.
                UsedDemoShortcuts = true;
                spawner.Boss.TakeDamage(spawner.Boss.Data.maxHealth);
                return;
            }
            else return;

            UsedDemoShortcuts = true;
        }

        // Esc và nút tạm dừng dùng chung hàm.
        // Đổi cả Current và timeScale để HUD và vật lý cùng phản ánh trạng thái mới.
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

        /// <summary>
        /// Campaign trả true khi đã tăng chỉ số phòng. Giữ nguyên robot và vũ khí, chỉ sạc lại pin.
        /// Nếu đang ở phòng cuối hoặc chơi riêng không có Campaign thì kết thúc bằng Win.
        /// </summary>
        public void BossDefeated()
        {
            if (Current != State.Playing) return;
            // BossDefeated của Campaign vừa kiểm tra vừa tăng Index nếu còn phòng.
            // Chỉ gọi một lần cho mỗi boss.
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

        // Áp dụng cùng một index cho thời gian, đợt quái, boss và nội thất.
        // Cả ba phòng cùng nằm trong scene Game.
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
                    // Giới hạn theo bán kính thật rồi tìm vị trí trống
                    // nếu nội thất của phòng mới chặn chỗ robot đứng.
                    body.position = room.ClearPosition(body.position, RoomBounds.RadiusOf(body.gameObject));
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

        // Khởi động lại từ scene hiện tại.
        // Mọi đối tượng của ván cũ được tạo lại theo dữ liệu đã lưu trong scene.
        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);  // Tải lại scene hiện tại để bắt đầu lượt mới.
        }

        // Chốt kết quả thắng một lần. Dừng thời gian trước khi báo cho giao diện.
        public void Win()
        {
            if (Current != State.Playing) return;
            Current = State.Won;
            Time.timeScale = 0f;
            RunTracker.Instance?.FinishRun(true);  // Chốt điểm trước khi EndScreen nhận Won.
            GameEvents.RaiseWon();
        }

        // Cạn pin kết thúc ván. Điều kiện đầu hàm ngăn phát kết quả lần nữa khi có nhiều nguồn sát thương.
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
