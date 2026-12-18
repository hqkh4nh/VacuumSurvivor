using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Nhận sự kiện lên cấp từ PlayerStats. Mỗi cấp cho một lượt chọn tối đa ba thẻ trong LevelUpPanel.
    public class UpgradeManager : MonoBehaviour
    {
        [SerializeField] List<UpgradeData> catalog = new List<UpgradeData>();
        [SerializeField] LevelUpPanel panel;

        // Lưu số lần chọn từng thẻ trong lượt chơi, tránh ghi tiến độ trực tiếp lên asset dùng chung.
        readonly Dictionary<UpgradeData, int> levels = new Dictionary<UpgradeData, int>();
        int pending;
        System.Random rng;

        public void Configure(List<UpgradeData> upgrades, LevelUpPanel levelUpPanel)
        {
            catalog = upgrades;
            panel = levelUpPanel;
        }

        void Awake() => rng = new System.Random();

        void OnEnable() => GameEvents.PlayerLevelChanged += OnLevelUp;
        void OnDisable() => GameEvents.PlayerLevelChanged -= OnLevelUp;

        void Update()
        {
            if (pending > 0) TryShowNext();
        }

        // pending đếm số lượt chưa xử lý nếu một lần nhặt bụi làm robot tăng nhiều cấp.
        void OnLevelUp(int level)
        {
            pending++;
            TryShowNext();
        }

        // Chỉ lấy lượt kế tiếp khi bảng cũ đã đóng. Hàm truyền vào Show sẽ nhận chỉ số thẻ được chọn.
        void TryShowNext()
        {
            if (panel == null || panel.IsOpen || pending <= 0) return;
            if (!GameManager.IsPlaying) return;
            pending--;

            var options = UpgradeRoll.Pick(catalog, LevelOf, 3, rng);
            if (options.Count == 0) return;   // Mọi thẻ đã đạt tối đa.
            panel.Show(options, i => Apply(options[i]));
        }

        int LevelOf(UpgradeData u) => levels.TryGetValue(u, out int l) ? l : 0;

        // Dùng số lần đã chọn làm chỉ số. Nếu mảng ngắn hơn số cấp, dùng lại giá trị cuối cùng.
        void Apply(UpgradeData u)
        {
            int lvl = LevelOf(u);
            float value = u.valuePerLevel[Mathf.Min(lvl, u.valuePerLevel.Length - 1)];
            ApplyEffect(u.type, value);
            levels[u] = lvl + 1;

            // Có thể lên cấp và chết cùng khung hình. Chỉ cho thời gian chạy tiếp khi trận còn diễn ra.
            if (GameManager.IsPlaying)
                Time.timeScale = 1f;
            TryShowNext();
        }

        // Nhánh vũ khí giao việc mở khóa hoặc lên cấp cho WeaponManager. Các nhánh còn lại sửa chỉ số trên robot.
        void ApplyEffect(UpgradeType type, float value)
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;

            var weapons = player.GetComponent<WeaponManager>();
            switch (type)
            {
                case UpgradeType.SuctionLevel: weapons?.AcquireOrUpgrade(WeaponKind.Suction); break;
                case UpgradeType.OrbitWeapon: weapons?.AcquireOrUpgrade(WeaponKind.Orbit); break;
                case UpgradeType.ProjectileWeapon: weapons?.AcquireOrUpgrade(WeaponKind.Projectile); break;
                case UpgradeType.TrailWeapon: weapons?.AcquireOrUpgrade(WeaponKind.Trail); break;
                case UpgradeType.LaserWeapon: weapons?.AcquireOrUpgrade(WeaponKind.Laser); break;
                case UpgradeType.PushWeapon: weapons?.AcquireOrUpgrade(WeaponKind.Push); break;
                case UpgradeType.MaxBattery:
                    player.GetComponent<PlayerStats>()?.AddMaxBattery(value);
                    break;
                case UpgradeType.MoveSpeed:
                    if (player.TryGetComponent<PlayerController>(out var controller))
                        controller.MoveSpeed += value;
                    break;
                case UpgradeType.MagnetRadius:
                    if (player.TryGetComponent<PlayerMagnet>(out var magnet))
                        magnet.RadiusMultiplier += value;
                    break;
                case UpgradeType.SuctionDamage:
                    var suction = player.GetComponentInChildren<SuctionWeapon>();
                    if (suction != null) suction.DamageMultiplier += value;
                    break;
                case UpgradeType.Dash:
                    player.GetComponent<PlayerController>()?.UpgradeDash(value);
                    break;
                case UpgradeType.MagnetBoost:
                    player.GetComponent<PlayerMagnet>()?.UpgradeBoost(value);
                    break;
            }
        }
    }
}
