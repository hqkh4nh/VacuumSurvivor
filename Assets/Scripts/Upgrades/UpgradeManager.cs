using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Nhận sự kiện lên cấp từ PlayerStats. Mỗi cấp cho một lượt chọn tối đa ba thẻ trong LevelUpPanel.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        [SerializeField] List<UpgradeData> catalog = new List<UpgradeData>();  // Danh sách nâng cấp có thể xuất hiện trong ván.
        [SerializeField] LevelUpPanel panel;  // Bảng nhận các lựa chọn và gửi về chỉ số thẻ vừa bấm.

        // Lưu số lần chọn từng thẻ trong lượt chơi, tránh ghi tiến độ trực tiếp lên asset dùng chung.
        readonly Dictionary<UpgradeData, int> levels = new Dictionary<UpgradeData, int>();
        int pending;  // Số lượt còn chờ nếu một lần nhặt tăng nhiều cấp.
        System.Random rng;  // Nguồn ngẫu nhiên dùng lại cho những lần rút thẻ.

        // Công cụ dựng scene nối danh sách dữ liệu với đúng bảng LevelUpPanel thuộc Canvas của scene.
        public void Configure(List<UpgradeData> upgrades, LevelUpPanel levelUpPanel)
        {
            catalog = upgrades;
            panel = levelUpPanel;
        }

        // Tạo một bộ sinh số khi khởi tạo để các lần chọn dùng chung một chuỗi ngẫu nhiên.
        void Awake() => rng = new System.Random();

        // PlayerLevelChanged báo robot lên cấp. Hủy đăng ký khi tắt để lần sau mỗi cấp chỉ thêm đúng một lượt.
        void OnEnable() => GameEvents.PlayerLevelChanged += OnLevelUp;
        void OnDisable() => GameEvents.PlayerLevelChanged -= OnLevelUp;

        // Thử lại lượt còn nợ khi có thể hiển thị, ví dụ sau khi đóng bảng cũ.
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

            // Chọn tối đa ba thẻ khác nhau.
            // Hàm i => Apply(options[i]) nhớ đúng bộ thẻ này cho tới khi người chơi bấm.
            var options = UpgradeRoll.Pick(catalog, LevelOf, 3, rng);
            if (options.Count == 0) return;  // Mọi thẻ đã đạt tối đa.
            panel.Show(options, i => Apply(options[i]));
        }

        // Một thẻ chưa có trong từ điển được xem là cấp 0 để lần lấy đầu dùng valuePerLevel[0].
        int LevelOf(UpgradeData u) => levels.TryGetValue(u, out int l) ? l : 0;

        // Dùng số lần đã chọn làm chỉ số. Nếu mảng ngắn hơn số cấp, dùng lại giá trị cuối cùng.
        void Apply(UpgradeData u)
        {
            int lvl = LevelOf(u);
            // Nếu có ít giá trị hơn số cấp, các cấp sau dùng lại giá trị cuối.
            // Dữ liệu phải có ít nhất một giá trị.
            float value = u.valuePerLevel[Mathf.Min(lvl, u.valuePerLevel.Length - 1)];
            ApplyEffect(u.type, value);
            levels[u] = lvl + 1;

            // Có thể lên cấp và chết cùng khung hình. Chỉ cho thời gian chạy tiếp khi trận còn diễn ra.
            if (GameManager.IsPlaying)
                Time.timeScale = 1f;
            TryShowNext();
        }

        // Nhánh vũ khí giao việc mở khóa hoặc lên cấp cho WeaponManager.
        // Các nhánh còn lại sửa chỉ số trên robot.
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
                // value cộng vào hệ số bán kính. Ví dụ 1 + 0,2 làm tầm cơ bản bằng 120% lúc đầu.
                case UpgradeType.MagnetRadius:
                    if (player.TryGetComponent<PlayerMagnet>(out var magnet))
                        magnet.RadiusMultiplier += value;
                    break;
                case UpgradeType.SuctionDamage:
                    var suction = player.GetComponentInChildren<SuctionWeapon>();
                    if (suction != null) suction.DamageMultiplier += value;
                    break;
                // Với Dash, value là số giây giảm hồi.
                // Với MagnetBoost, value là phần bán kính cộng thêm khi bấm E.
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
