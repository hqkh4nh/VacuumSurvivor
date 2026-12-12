using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Displays the run state published by GameEvents on the authored Canvas.
    public class HUD : MonoBehaviour
    {
        [SerializeField] UnityEngine.UI.Image batteryFill;
        [SerializeField] UnityEngine.UI.Image dustFill;
        [SerializeField] UnityEngine.UI.Image batteryIcon;
        [SerializeField] UnityEngine.UI.Text batteryLabel;
        [SerializeField] UnityEngine.UI.Text dustLabel;
        [SerializeField] UnityEngine.UI.Text roomLabel;
        [SerializeField] UnityEngine.UI.Text timerLabel;
        [SerializeField] UnityEngine.UI.Text levelLabel;
        [SerializeField] UnityEngine.UI.Text weaponLabel;
        [SerializeField] UnityEngine.UI.Text abilityLabel;
        [SerializeField] SkillSlotView waterSkillSlot;
        [SerializeField] SkillSlotView dashSkillSlot;
        [SerializeField] SkillSlotView magnetSkillSlot;
        [SerializeField] EquipmentBarView equipmentBar;
        [SerializeField] GameObject bossBar;
        [SerializeField] UnityEngine.UI.Image bossFill;
        [SerializeField] UnityEngine.UI.Image bossDamageTrail;
        [SerializeField] UnityEngine.UI.Text bossLabel;

        float batteryPercent = 1f;
        float dustTarget;
        float dustDisplayed;
        float bossMax = 1f;
        float bossTarget = 1f;
        float bossTrail = 1f;
        bool batteryHit;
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
        Vector3Int abilityTenths = Vector3Int.one * -1;
        bool magnetActive;

        void Awake()
        {
            SetBar(dustFill, 0f);
            dustFill.color = UITheme.Honey;
            bossBar.SetActive(false);
        }

        void OnEnable()
        {
            GameEvents.BatteryChanged += OnBattery;
            GameEvents.DustChanged += OnDust;
            GameEvents.PlayerLevelChanged += OnLevel;
            GameEvents.WeaponsChanged += OnWeapons;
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
            GameEvents.WeaponsChanged -= OnWeapons;
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossHealthChanged -= OnBossHealth;
            GameEvents.LevelChanged -= OnLevelChanged;
            GameEvents.PlayerHurt -= OnPlayerHurt;
        }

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

            if (weaponManager != null) OnWeapons(weaponManager.Summary());
        }

        void Update()
        {
            UpdateClock();
            UpdateAbilities();

            bool low = batteryPercent < 0.3f;
            batteryHit = batteryHit && Time.unscaledTime < batteryHitUntil;
            if (low || batteryHit)
            {
                var color = batteryHit ? UITheme.Cream : UITheme.Coral;
                color.a = low ? 0.82f + 0.18f * Mathf.Cos(Time.unscaledTime * 5f) : 1f;
                batteryFill.color = color;
                if (batteryIcon != null) batteryIcon.color = color;
            }
            else if (batteryFill.color != UITheme.Battery(batteryPercent))
            {
                batteryFill.color = UITheme.Battery(batteryPercent);
                if (batteryIcon != null) batteryIcon.color = Color.white;
            }

            float step = Time.unscaledDeltaTime;
            if (dustDisplayed != dustTarget)
            {
                dustDisplayed = Mathf.MoveTowards(dustDisplayed, dustTarget, step * 3.5f);
                SetBar(dustFill, dustDisplayed);
            }

            if (bossBar.activeSelf && bossTrail != bossTarget)
            {
                bossTrail = Mathf.MoveTowards(bossTrail, bossTarget, step * 0.9f);
                SetBar(bossDamageTrail, bossTrail);
            }
        }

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

            if (abilityLabel == null || !abilityLabel.gameObject.activeInHierarchy ||
                controller == null || magnet == null || water == null) return;

            bool active = magnet.BoostRemaining > 0f;

            var tenths = new Vector3Int(
                Mathf.CeilToInt(water.CooldownRemaining * 10f),
                Mathf.CeilToInt(controller.DashCooldownRemaining * 10f),
                Mathf.CeilToInt((active ? magnet.BoostRemaining : magnet.BoostCooldownRemaining) * 10f));
            if (tenths == abilityTenths && active == magnetActive) return;

            abilityTenths = tenths;
            magnetActive = active;
            string boost = active ? $"Đang hút {CooldownText(tenths.z)}" : $"Hút bụi {CooldownText(tenths.z)}";
            abilityLabel.text = $"Nước {CooldownText(tenths.x)}   ·   [Space] Lướt {CooldownText(tenths.y)}   ·   [E] {boost}";
        }

        static string CooldownText(int tenths) => tenths == 0 ? "Sẵn sàng" : $"{tenths / 10f:0.0}s";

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

        // Divide last so a whole percentage such as 15/100 cannot round up to 16.
        internal static int DisplayPercent(float current, float max) =>
            max > 0f ? Mathf.CeilToInt(100f * Mathf.Clamp(current, 0f, max) / max) : 0;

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

        void OnPlayerHurt()
        {
            batteryHit = true;
            batteryHitUntil = Time.unscaledTime + 0.17f;
        }

        void OnDust(int current, int needed)
        {
            dustTarget = needed > 0 ? Mathf.Clamp01((float)current / needed) : 0f;
            dustLabel.text = $"Bụi {current}/{needed}";
        }

        void OnLevel(int level)
        {
            levelLabel.text = $"Cấp {level}";
            dustDisplayed = dustTarget;
            SetBar(dustFill, dustDisplayed);
        }

        void OnWeapons(string summary)
        {
            if (weaponManager == null && GameManager.Instance != null && GameManager.Instance.Player != null)
                weaponManager = GameManager.Instance.Player.GetComponent<WeaponManager>();
            if (equipmentBar != null && weaponManager != null)
                equipmentBar.Refresh(weaponManager.Weapons);

            if (weaponLabel == null || !weaponLabel.gameObject.activeInHierarchy) return;
            var weapons = summary.Split(new[] { "  " }, System.StringSplitOptions.RemoveEmptyEntries);
            weaponLabel.text = string.Join("  ·  ", weapons, 0, Mathf.Min(3, weapons.Length));
            if (weapons.Length > 3)
                weaponLabel.text += "\n" + string.Join("  ·  ", weapons, 3, weapons.Length - 3);
        }

        void OnLevelChanged(int index, string name)
        {
            room = name;
            bossLabel.text = name == "Nhà bếp" ? "MÁY HÚT BỤI CŨ" : "CON MÈO";
        }

        void OnBossSpawned(float max)
        {
            bossMax = max > 0f ? max : 1f;
            bossTarget = bossTrail = 1f;
            SetBar(bossFill, bossTarget);
            SetBar(bossDamageTrail, bossTrail);
            bossBar.SetActive(true);
            PanelEntrance.Play(bossBar);
        }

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

        static void SetBar(Image fill, float progress)
        {
            var rect = fill.rectTransform;
            var anchors = rect.anchorMax;
            if (anchors.x != progress)
            {
                anchors.x = progress;
                rect.anchorMax = anchors;
            }
            // The inset fill has a negative size delta. Hide it below its minimum usable width.
            fill.enabled = progress * ((RectTransform)rect.parent).rect.width + rect.sizeDelta.x > 0f;
        }
    }
}
