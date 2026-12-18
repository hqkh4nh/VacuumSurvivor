using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Hiển thị trạng thái trận trên Canvas có sẵn. GameEvents báo thay đổi dữ liệu, Update xử lý đồng hồ và hiệu ứng.
    public class HUD : MonoBehaviour
    {
        [SerializeField] Image batteryFill;
        [SerializeField] Image dustFill;
        [SerializeField] Image batteryIcon;
        [SerializeField] Text batteryLabel;
        [SerializeField] Text dustLabel;
        [SerializeField] Text roomLabel;
        [SerializeField] Text timerLabel;
        [SerializeField] Text levelLabel;
        [SerializeField] SkillSlotView waterSkillSlot;
        [SerializeField] SkillSlotView dashSkillSlot;
        [SerializeField] SkillSlotView magnetSkillSlot;
        [SerializeField] EquipmentBarView equipmentBar;
        [SerializeField] GameObject bossBar;
        [SerializeField] Image bossFill;
        [SerializeField] Image bossDamageTrail;
        [SerializeField] Text bossLabel;

        float batteryPercent = 1f;
        float dustTarget;
        float dustDisplayed;
        float bossMax = 1f;
        float bossTarget = 1f;
        float bossTrail = 1f;
        float batteryHitUntil;
        string room = "Phòng khách";
        string clockRoom;
        int clockSecond = -1;
        bool clockPaused;
        bool clockBossWarning;
        int batteryNumber = -1;
        bool batteryLow;
        PlayerController controller;
        PlayerMagnet magnet;
        ProjectileWeapon water;
        WeaponManager weaponManager;

        void Awake()
        {
            SetBar(dustFill, 0f);
            dustFill.color = UITheme.Honey;
            bossBar.SetActive(false);
        }

        // Đăng ký khi HUD hoạt động và hủy đối xứng trong OnDisable để tránh nhận sự kiện lặp khi chơi lại.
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

        // Nối các ô kỹ năng với hàm của robot để bấm chuột và dùng phím cùng tuân theo thời gian hồi.
        void Start()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;
            controller = player.GetComponent<PlayerController>();
            magnet = player.GetComponent<PlayerMagnet>();
            water = player.GetComponentInChildren<ProjectileWeapon>(true);
            weaponManager = player.GetComponent<WeaponManager>();
            if (dashSkillSlot != null) dashSkillSlot.BindAction(() => { if (controller != null) controller.TryDash(); });
            if (magnetSkillSlot != null) magnetSkillSlot.BindAction(() => { if (magnet != null) magnet.TryTriggerBoost(); });

            var stats = player.GetComponent<PlayerStats>();
            if (stats != null)
            {
                OnBattery(stats.Battery, stats.MaxBattery);
                OnDust(stats.Dust, stats.DustForNext);
                OnLevel(stats.Level);
            }

            RefreshEquipment();
        }

        void Update()
        {
            UpdateClock();
            UpdateAbilities();

            bool batteryHit = Time.unscaledTime < batteryHitUntil;
            var color = batteryHit ? UITheme.Cream : UITheme.Battery(batteryPercent);
            if (batteryLow)
                color.a = 0.82f + 0.18f * Mathf.Cos(Time.unscaledTime * 5f);
            batteryFill.color = color;
            if (batteryIcon != null) batteryIcon.color = batteryLow || batteryHit ? color : Color.white;

            // Dùng thời gian thực cho hiệu ứng giao diện để các thanh vẫn tiến về giá trị đích khi game dừng.
            float step = Time.unscaledDeltaTime;
            if (dustDisplayed != dustTarget)
            {
                dustDisplayed = Mathf.MoveTowards(dustDisplayed, dustTarget, step * 3.5f);
                SetBar(dustFill, dustDisplayed);
            }

            if (bossBar.activeSelf && bossTrail != bossTarget)
            {
                // Thanh phụ giảm chậm hơn thanh máu chính. Khoảng cách giữa hai thanh cho biết lượng máu boss vừa mất.
                bossTrail = Mathf.MoveTowards(bossTrail, bossTarget, step * 0.9f);
                SetBar(bossDamageTrail, bossTrail);
            }
        }

        // HUD chỉ đọc thời gian còn lại từ kỹ năng. PlayerController và PlayerMagnet mới quyết định khi nào được dùng.
        void UpdateAbilities()
        {
            if (waterSkillSlot != null && water != null)
                waterSkillSlot.SetState(water.CooldownRemaining, water.CooldownDuration, locked: !water.Owned);
            if (dashSkillSlot != null && controller != null)
                dashSkillSlot.SetState(controller.DashCooldownRemaining, controller.DashCooldownDuration);
            if (magnetSkillSlot != null && magnet != null)
            {
                bool boostActive = magnet.BoostRemaining > 0f;
                magnetSkillSlot.SetState(
                    magnet.BoostCooldownRemaining,
                    magnet.BoostCooldownDuration,
                    isActive: boostActive,
                    activeRemaining: magnet.BoostRemaining,
                    activeTotal: magnet.BoostDuration);
            }
        }

        // Hiện cảnh báo trong 10 giây cuối trước boss. Chỉ ghi lại chữ khi giây, trạng thái hoặc phòng thay đổi.
        void UpdateClock()
        {
            var manager = GameManager.Instance;
            if (manager == null) return;
            int second = Mathf.Max(0, (int)manager.Elapsed);
            bool paused = manager.Current == GameManager.State.Paused;
            bool bossWarning = !manager.BossPhase && manager.SliceDuration - manager.Elapsed <= 10f;
            if (second == clockSecond && paused == clockPaused && bossWarning == clockBossWarning && room == clockRoom) return;

            clockSecond = second;
            clockPaused = paused;
            clockBossWarning = bossWarning;
            clockRoom = room;
            roomLabel.text = paused ? "TẠM DỪNG" : bossWarning ? "BOSS SẮP ĐẾN" : room.ToUpperInvariant();
            roomLabel.color = bossWarning && !paused ? UITheme.Warning : UITheme.Teal;
            timerLabel.text = $"{second / 60:00}:{second % 60:00}";
        }

        // Nhân 100 trước rồi mới chia để 15/100 không bị làm tròn lên 16 do sai số số thực.
        internal static int DisplayPercent(float current, float max) =>
            max > 0f ? Mathf.CeilToInt(100f * Mathf.Clamp(current, 0f, max) / max) : 0;

        // Cảnh báo dưới 30% xét theo tỉ lệ thật. Số in ra làm tròn lên để pin còn rất ít vẫn hiện 1%.
        void OnBattery(float current, float max)
        {
            batteryPercent = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            SetBar(batteryFill, batteryPercent);
            int number = DisplayPercent(current, max);
            bool low = batteryPercent < 0.3f;
            if (number == batteryNumber && low == batteryLow) return;

            batteryNumber = number;
            batteryLow = low;
            batteryLabel.color = low ? UITheme.Warning : UITheme.Ink;
            batteryLabel.text = low ? $"PIN YẾU · {number}%" : $"PIN {number}%";
        }

        void OnPlayerHurt() => batteryHitUntil = Time.unscaledTime + 0.17f;

        // Ép current sang float để phép chia giữ phần lẻ, ví dụ 3/9 cho một phần ba thanh bụi.
        void OnDust(int current, int needed)
        {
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

        void RefreshEquipment()
        {
            if (equipmentBar != null && weaponManager != null)
                equipmentBar.Refresh(weaponManager);
        }

        // LevelChanged là đổi phòng. PlayerLevelChanged mới là tăng cấp robot.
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

        // Thanh chính nhảy thẳng đến máu mới. Nếu máu tăng thì kéo thanh phụ lên cùng để nó không thấp hơn thanh chính.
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

        // Thay neo phải của RectTransform theo tỉ lệ từ 0 đến 1 để độ dài thanh bám theo chiều rộng khung cha.
        static void SetBar(Image fill, float progress)
        {
            var rect = fill.rectTransform;
            var anchors = rect.anchorMax;
            if (anchors.x != progress)
            {
                anchors.x = progress;
                rect.anchorMax = anchors;
            }
            // Thanh có lề âm nên phải ẩn nếu chiều rộng còn lại sau khi trừ lề không đủ để vẽ.
            fill.enabled = progress * ((RectTransform)rect.parent).rect.width + rect.sizeDelta.x > 0f;
        }
    }
}
