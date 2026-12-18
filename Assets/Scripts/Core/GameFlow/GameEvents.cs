using System;

namespace VacuumSurvivor
{
    /// Kênh thông báo chung. Ví dụ PlayerStats báo thay đổi pin để HUD vẽ lại và Sfx phát cảnh báo.
    /// Sự kiện static tồn tại qua lần tải scene. Đăng ký ở OnEnable thì nhớ hủy ở OnDisable.
    public static class GameEvents
    {
        public static event Action<float, float> BatteryChanged;   // Pin hiện tại và dung lượng tối đa.
        public static event Action<int, int> DustChanged;          // Bụi dư trong cấp hiện tại và ngưỡng lên cấp.
        public static event Action<int> DustCollected;  // Toàn bộ lượng vừa nhặt để RunTracker cộng điểm.
        public static event Action DockEngaged;
        public static event Action<int> PlayerLevelChanged;        // Cấp mới của robot.
        public static event Action WeaponsChanged;
        public static event Action Won;
        public static event Action Lost;
        public static event Action BossPhase;                      // Hết giai đoạn sinh tồn, bắt đầu đánh boss.
        public static event Action<int, string> LevelChanged;      // Chỉ số và tên phòng, độc lập với cấp robot.
        public static event Action<float> BossSpawned;             // Máu tối đa khi boss xuất hiện.
        public static event Action<float, float> BossHealthChanged; // Máu hiện tại và tối đa.
        public static event Action PlayerHurt;                     // Robot thực sự chịu sát thương tiếp xúc.
        public static event Action Shot;                           // Một loạt đạn vừa bắn.
        public static event Action<PowerUpKind> PowerUpCollected;  // Loại vật phẩm vừa nhặt.

        // Chỉ lớp khai báo event mới phát được nó. ?.Invoke gọi các hàm đã đăng ký nếu có người nghe.
        public static void RaiseBattery(float current, float max) => BatteryChanged?.Invoke(current, max);
        public static void RaiseDust(int current, int needed) => DustChanged?.Invoke(current, needed);
        public static void RaiseDustCollected(int amount) => DustCollected?.Invoke(amount);
        public static void RaiseDockEngaged() => DockEngaged?.Invoke();
        public static void RaisePlayerLevel(int level) => PlayerLevelChanged?.Invoke(level);
        public static void RaiseWeapons() => WeaponsChanged?.Invoke();
        public static void RaiseWon() => Won?.Invoke();
        public static void RaiseLost() => Lost?.Invoke();
        public static void RaiseBossPhase() => BossPhase?.Invoke();
        public static void RaiseLevelChanged(int index, string name) => LevelChanged?.Invoke(index, name);
        public static void RaiseBossSpawned(float max) => BossSpawned?.Invoke(max);
        public static void RaiseBossHealth(float current, float max) => BossHealthChanged?.Invoke(current, max);
        public static void RaisePlayerHurt() => PlayerHurt?.Invoke();
        public static void RaiseShot() => Shot?.Invoke();
        public static void RaisePowerUp(PowerUpKind kind) => PowerUpCollected?.Invoke(kind);
    }
}
