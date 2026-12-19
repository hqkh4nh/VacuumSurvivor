using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// HUD là bảng thông tin trên Canvas trong trận.
    /// Các trường SerializeField nối sẵn với đối tượng trong prefab.
    /// GameEvents chuyển dữ liệu mới tới HUD, còn Update xử lý đồng hồ và hiệu ứng cần chạy mỗi khung hình.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [SerializeField] Image batteryFill;  // Phần màu biểu diễn pin còn lại.
        [SerializeField] Image dustFill;  // Thanh tiến độ bụi của cấp đang chơi.
        [SerializeField] Image batteryIcon;  // Biểu tượng đổi màu khi pin yếu hoặc robot vừa trúng đòn.
        [SerializeField] Text batteryLabel;  // Số phần trăm, cảnh báo pin yếu hoặc chữ GOD MODE.
        [SerializeField] Text dustLabel;  // Số bụi đang có và ngưỡng cần để lên cấp.
        [SerializeField] Text roomLabel;  // Tên phòng, thông báo pause hoặc cảnh báo boss.
        [SerializeField] Text timerLabel;  // Thời gian đã chơi ở phòng hiện tại, dạng phút và giây.
        [SerializeField] Text levelLabel;  // Cấp robot, độc lập với số thứ tự phòng.
        [SerializeField] SkillSlotView waterSkillSlot;  // Ô vòi nước tự động, có thể ở trạng thái khóa.
        [SerializeField] SkillSlotView dashSkillSlot;  // Ô lướt bằng Space hoặc bấm chuột.
        [SerializeField] SkillSlotView magnetSkillSlot;  // Ô E hiển thị cả thời gian tác dụng lẫn thời gian hồi.
        [SerializeField] EquipmentBarView equipmentBar;  // Sáu ô trang bị, mỗi ô tra theo loại vũ khí.
        [SerializeField] GameObject bossBar;  // Đối tượng cha dùng để ẩn hoặc hiện cả cụm máu boss.
        [SerializeField] Image bossFill;  // Lớp chính cập nhật ngay khi boss thay đổi máu.
        [SerializeField] Image bossDamageTrail;  // Lớp phía sau giữ lại vệt máu vừa mất rồi thu dần.
        [SerializeField] Text bossLabel;  // Tên boss được chọn khi đổi phòng.

        float batteryPercent = 1f;  // Tỉ lệ pin từ 0 đến 1, dùng để vẽ và chọn màu.
        float dustTarget;  // Tỉ lệ bụi thực tế cần đạt sau lần nhặt gần nhất.
        float dustDisplayed;  // Tỉ lệ đang vẽ, tiến dần về dustTarget.
        float bossMax = 1f;  // Máu tối đa dùng làm mẫu số. Dùng 1 trước khi có dữ liệu hợp lệ.
        float bossTarget = 1f;  // Tỉ lệ máu hiện tại của boss sau khi chuẩn hóa.
        float bossTrail = 1f;  // Tỉ lệ máu đang hiển thị ở lớp vệt sát thương.
        float batteryHitUntil;  // Mốc thời gian thực kết thúc chớp sáng khi trúng đòn.
        string room = "Phòng khách";  // Tên được thay thế khi nhận LevelChanged.
        string clockRoom;  // Tên đã dùng ở lần vẽ đồng hồ trước.
        int clockSecond = -1;  // Giây đã hiển thị. -1 buộc vẽ lần đầu dù đồng hồ ở 00:00.
        bool clockPaused;  // Trạng thái pause ở lần cập nhật nhãn gần nhất.
        bool clockBossWarning;  // Đã hiện cảnh báo boss hay chưa ở lần vẽ trước.
        int batteryNumber = -1;  // Phần trăm đã làm tròn dùng để so với chữ đang hiện.
        bool batteryLow;  // Xét theo tỉ lệ thật để biết khi nào cần cảnh báo dưới 30%.
        bool showingGodMode;  // Nhớ chế độ hiển thị gần nhất dù số phần trăm không đổi.
        PlayerController controller;  // Nguồn thời gian hồi và thao tác lướt.
        PlayerMagnet magnet;  // Nguồn thời gian hút tăng cường và hồi chiêu E.
        ProjectileWeapon water;  // Vũ khí cung cấp thời gian chờ của vòi nước.
        WeaponManager weaponManager;  // Danh sách trang bị mà EquipmentBarView cần đọc.

        // Đặt giao diện về trạng thái ban đầu trước khi nhận số liệu thực của lượt chơi.
        void Awake()
        {
            SetBar(dustFill, 0f);
            dustFill.color = UITheme.Honey;
            bossBar.SetActive(false);
        }

        // Đây là mẫu Observer. HUD đăng ký bằng += để GameEvents gọi đúng hàm khi có thông báo.
        // Ví dụ PlayerStats gọi RaiseBattery, BatteryChanged chuyển
        // lượng pin hiện tại và dung lượng tối đa tới OnBattery.
        void OnEnable()
        {
            GameEvents.BatteryChanged += OnBattery;
            GameEvents.DustChanged += OnDust;
            GameEvents.PlayerLevelChanged += OnLevel;
            GameEvents.WeaponsChanged += RefreshEquipment;
            GameEvents.BossSpawned += OnBossSpawned;
            GameEvents.BossHealthChanged += OnBossHealth;
            GameEvents.LevelChanged += OnLevelChanged;
            GameEvents.PlayerHurt += OnPlayerHurt;
        }

        // Gỡ đúng các hàm đã đăng ký.
        // Nếu thiếu bước này, bật lại HUD có thể khiến cùng sự kiện gọi một hàm nhiều lần.
        void OnDisable()
        {
            GameEvents.BatteryChanged -= OnBattery;
            GameEvents.DustChanged -= OnDust;
            GameEvents.PlayerLevelChanged -= OnLevel;
            GameEvents.WeaponsChanged -= RefreshEquipment;
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossHealthChanged -= OnBossHealth;
            GameEvents.LevelChanged -= OnLevelChanged;
            GameEvents.PlayerHurt -= OnPlayerHurt;
        }

        // Tìm các component một lần khi bắt đầu để UpdateAbilities có thể đọc thời gian mỗi khung hình.
        void Start()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;
            controller = player.GetComponent<PlayerController>();
            magnet = player.GetComponent<PlayerMagnet>();
            // true cho phép tìm vòi nước ngay cả khi GameObject chứa nó đang tắt.
            water = player.GetComponentInChildren<ProjectileWeapon>(true);
            weaponManager = player.GetComponent<WeaponManager>();
            // Biểu thức () => ... truyền thao tác để chạy khi nhấn nút. Dùng chung TryDash và TryTriggerBoost
            // với phím Space và E để giữ cùng điều kiện kích hoạt và hồi chiêu.
            if (dashSkillSlot != null) dashSkillSlot.BindAction(() => { if (controller != null) controller.TryDash(); });
            if (magnetSkillSlot != null) magnetSkillSlot.BindAction(() => { if (magnet != null) magnet.TryTriggerBoost(); });

            // Đồng bộ các giá trị hiện có phòng trường hợp thông báo đầu tiên được phát trước khi HUD đăng ký.
            var stats = player.GetComponent<PlayerStats>();
            if (stats != null)
            {
                OnBattery(stats.Battery, stats.MaxBattery);
                OnDust(stats.Dust, stats.DustForNext);
                OnLevel(stats.Level);
            }

            RefreshEquipment();
        }

        // Cập nhật đồng hồ và kỹ năng theo thời gian.
        // Những thông tin như tên phòng hoặc cấp robot do sự kiện thay đổi.
        void Update()
        {
            UpdateClock();
            UpdateAbilities();

            // So sánh với thời gian thực để chớp màu trúng đòn đúng 0,17 giây. Pin yếu còn có alpha dao động
            // từ 0,64 đến 1 vì Cos chỉ nhận giá trị từ -1 đến 1.
            bool batteryHit = Time.unscaledTime < batteryHitUntil;
            var color = batteryHit ? UITheme.Cream : UITheme.Battery(batteryPercent);
            if (batteryLow)
                color.a = 0.82f + 0.18f * Mathf.Cos(Time.unscaledTime * 5f);
            batteryFill.color = color;
            if (batteryIcon != null) batteryIcon.color = batteryLow || batteryHit ? color : Color.white;

            // step tính bằng giây thực. MoveTowards giới hạn mức đổi mỗi khung và dừng đúng ở đích.
            float step = Time.unscaledDeltaTime;
            if (dustDisplayed != dustTarget)
            {
                // Tốc độ 3,5 thanh/giây. Từ 0 lên 0,35 mất khoảng 0,1 giây nếu không nhận thêm bụi.
                dustDisplayed = Mathf.MoveTowards(dustDisplayed, dustTarget, step * 3.5f);
                SetBar(dustFill, dustDisplayed);
            }

            if (bossBar.activeSelf && bossTrail != bossTarget)
            {
                // Nếu máu từ 400 xuống 300, thanh chính về 0,75 ngay.
                // Lớp sau mất khoảng 0,25 / 0,9 = 0,28 giây để bắt kịp.
                bossTrail = Mathf.MoveTowards(bossTrail, bossTarget, step * 0.9f);
                SetBar(bossDamageTrail, bossTrail);
            }
        }

        // HUD đọc thời gian còn lại từ các kỹ năng.
        // SetState nhận thời gian còn lại và tổng thời gian để tính tỉ lệ phủ.
        void UpdateAbilities()
        {
            if (waterSkillSlot != null && water != null)
                waterSkillSlot.SetState(water.CooldownRemaining, water.CooldownDuration, locked: !water.Owned);
            if (dashSkillSlot != null && controller != null)
                dashSkillSlot.SetState(controller.DashCooldownRemaining, controller.DashCooldownDuration);
            if (magnetSkillSlot != null && magnet != null)
            {
                // E có thể đang có hiệu lực trong lúc bộ đếm hồi đã chạy.
                // Truyền cả hai để ô ưu tiên hiển thị phần đang dùng.
                bool boostActive = magnet.BoostRemaining > 0f;
                magnetSkillSlot.SetState(
                    magnet.BoostCooldownRemaining,
                    magnet.BoostCooldownDuration,
                    isActive: boostActive,
                    activeRemaining: magnet.BoostRemaining,
                    activeTotal: magnet.BoostDuration);
            }
        }

        // Hiển thị số giây đã qua trong phòng.
        // Tên phòng nhường chỗ cho cảnh báo 10 giây trước boss hoặc nhãn tạm dừng.
        void UpdateClock()
        {
            var manager = GameManager.Instance;
            if (manager == null) return;
            int second = Mathf.Max(0, (int)manager.Elapsed);
            bool paused = manager.Current == GameManager.State.Paused;
            // Cảnh báo bật khi chưa vào pha boss và thời gian còn lại tối đa 10 giây.
            // Ví dụ phòng 180 giây bắt đầu báo từ 02:50. Khi tạm dừng, nhãn TẠM DỪNG được ưu tiên.
            bool bossWarning = !manager.BossPhase && manager.SliceDuration - manager.Elapsed <= 10f;
            // So cả bốn giá trị vì người chơi có thể tạm dừng hoặc đổi phòng dù số giây hiển thị chưa đổi.
            if (second == clockSecond && paused == clockPaused && bossWarning == clockBossWarning && room == clockRoom) return;

            clockSecond = second;
            clockPaused = paused;
            clockBossWarning = bossWarning;
            clockRoom = room;
            roomLabel.text = paused ? "TẠM DỪNG" : bossWarning ? "BOSS SẮP ĐẾN" : room.ToUpperInvariant();
            roomLabel.color = bossWarning && !paused ? UITheme.Warning : UITheme.Teal;
            // Phép chia nguyên cho 60 lấy phút, phần dư là giây. Định dạng 00 giữ hai chữ số cho mỗi phần.
            timerLabel.text = $"{second / 60:00}:{second % 60:00}";
        }

        // Nhân 100 trước khi chia để giảm sai số khi làm tròn lên. Ví dụ 15/100 cần hiển thị đúng 15%.
        // Nếu lượng pin dương nhưng chưa tới 1% thì vẫn hiện 1% thay vì 0%.
        internal static int DisplayPercent(float current, float max) =>
            max > 0f ? Mathf.CeilToInt(100f * Mathf.Clamp(current, 0f, max) / max) : 0;

        // Tách tỉ lệ thật khỏi số nguyên hiển thị.
        // Với 29,8/100, nhãn đã làm tròn thành 30% nhưng pin vẫn dưới ngưỡng.
        void OnBattery(float current, float max)
        {
            batteryPercent = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            SetBar(batteryFill, batteryPercent);
            int number = DisplayPercent(current, max);
            bool low = batteryPercent < 0.3f;
            // Thanh đã cập nhật. Chỉ bỏ qua việc ghi chữ khi số, mức cảnh báo và chế độ bất tử đều giữ nguyên.
            // Phím 3 trong chế độ demo có thể đổi GodMode lúc lượng pin vẫn như cũ.
            if (number == batteryNumber && low == batteryLow && showingGodMode == GameManager.GodMode) return;

            batteryNumber = number;
            batteryLow = low;
            showingGodMode = GameManager.GodMode;
            batteryLabel.color = showingGodMode ? UITheme.Teal : low ? UITheme.Warning : UITheme.Ink;
            batteryLabel.text = showingGodMode ? "GOD MODE" : low ? $"PIN YẾU · {number}%" : $"PIN {number}%";
        }

        // Chỉ lưu thời điểm hết sáng. Update tự trả về màu pin khi thời gian thực vượt qua mốc này.
        void OnPlayerHurt() => batteryHitUntil = Time.unscaledTime + 0.17f;

        // current là bụi tính cho cấp này, needed là ngưỡng tiếp theo.
        // Tổng bụi cả lượt trên EndScreen lấy từ RunTracker.
        void OnDust(int current, int needed)
        {
            // Ép current sang float để giữ phần lẻ.
            // Với 3/10, đích của thanh là 0,3 còn nhãn đổi ngay thành Bụi 3/10.
            dustTarget = needed > 0 ? Mathf.Clamp01((float)current / needed) : 0f;
            dustLabel.text = $"Bụi {current}/{needed}";
        }

        // Khi lên cấp, đặt thanh về phần bụi dư ngay để tránh hiệu ứng trông như vừa mất bụi.
        void OnLevel(int level)
        {
            levelLabel.text = $"Cấp {level}";
            dustDisplayed = dustTarget;
            SetBar(dustFill, dustDisplayed);
        }

        // Làm mới ô trang bị ở đầu trận và khi có WeaponsChanged, tránh phải duyệt lại sáu ô mỗi khung hình.
        void RefreshEquipment()
        {
            if (equipmentBar != null && weaponManager != null)
                equipmentBar.Refresh(weaponManager);
        }

        // LevelChanged là đổi phòng. PlayerLevelChanged mới là tăng cấp robot.
        // Ở đây tên phòng cũng quyết định tên boss.
        void OnLevelChanged(int index, string name)
        {
            room = name;
            bossLabel.text = name == "Nhà bếp" ? "MÁY HÚT BỤI CŨ" : "CON MÈO";
        }

        // Đưa cả hai lớp máu về đầy khi boss mới xuất hiện để không giữ vệt sát thương của boss phòng trước.
        void OnBossSpawned(float max)
        {
            bossMax = max > 0f ? max : 1f;
            bossTarget = bossTrail = 1f;
            SetBar(bossFill, bossTarget);
            SetBar(bossDamageTrail, bossTrail);
            bossBar.SetActive(true);
            PanelEntrance.Play(bossBar);
        }

        // Thanh chính nhảy thẳng đến máu mới.
        // Nếu máu tăng thì kéo thanh phụ lên cùng để nó không thấp hơn thanh chính.
        void OnBossHealth(float current, float max)
        {
            if (max > 0f) bossMax = max;
            bossTarget = Mathf.Clamp01(current / bossMax);
            SetBar(bossFill, bossTarget);
            if (bossTarget > bossTrail)
            {
                bossTrail = bossTarget;
                SetBar(bossDamageTrail, bossTrail);
            }
            if (current <= 0f) bossBar.SetActive(false);
        }

        // Đổi neo phải của RectTransform theo progress từ 0 đến 1.
        // Ví dụ 0,75 lấy 75% chiều rộng khung cha trước khi trừ lề.
        static void SetBar(Image fill, float progress)
        {
            var rect = fill.rectTransform;
            var anchors = rect.anchorMax;
            if (anchors.x != progress)
            {
                anchors.x = progress;
                rect.anchorMax = anchors;
            }
            // Thanh có sizeDelta.x âm để chừa lề.
            // Nếu phần còn lại không đủ rộng thì tắt Image để thanh không bị vẽ ngược.
            fill.enabled = progress * ((RectTransform)rect.parent).rect.width + rect.sizeDelta.x > 0f;
        }
    }
}
