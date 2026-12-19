using System;

namespace VacuumSurvivor
{
    /// <summary>
    /// Kênh thông báo chung theo mẫu Observer.
    /// Ví dụ PlayerStats báo thay đổi pin để HUD vẽ lại và Sfx phát cảnh báo.
    /// Action mô tả hàm không trả kết quả. Action&lt;float, float&gt; yêu cầu hàm nhận hai số thực theo đúng
    /// thứ tự. Đăng ký với += khi bật, hủy bằng -= khi tắt để tránh nhận lặp sau khi tải lại scene.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<float, float> BatteryChanged;  // Lượng pin hiện tại rồi đến dung lượng tối đa.
        public static event Action<int, int> DustChanged;  // Bụi dư trong cấp hiện tại và ngưỡng lên cấp.
        public static event Action<int> DustCollected;  // Toàn bộ lượng vừa nhặt để RunTracker cộng điểm.
        public static event Action DockEngaged;  // Robot vừa bắt đầu sử dụng đế sạc.
        public static event Action<int> PlayerLevelChanged;  // Cấp mới của robot.
        public static event Action WeaponsChanged;  // Làm mới trang bị sau khi mở khóa hoặc tăng cấp.
        public static event Action Won;  // Ván kết thúc do đã hạ boss cuối.
        public static event Action Lost;  // Ván kết thúc do robot cạn pin.
        public static event Action BossPhase;  // Hết giai đoạn sinh tồn, bắt đầu đánh boss.
        public static event Action<int, string> LevelChanged;  // Chỉ số và tên phòng, độc lập với cấp robot.
        public static event Action<float> BossSpawned;  // Máu tối đa khi boss xuất hiện.
        public static event Action<float, float> BossHealthChanged;  // Máu hiện tại và tối đa.
        public static event Action PlayerHurt;  // Robot thực sự chịu sát thương tiếp xúc.
        public static event Action Shot;  // Một loạt đạn vừa bắn.
        public static event Action<PowerUpKind> PowerUpCollected;  // Loại vật phẩm vừa nhặt.

        // Chỉ lớp khai báo event mới phát được nó. Các hàm Raise giúp nơi khác gửi thông báo.
        // ?.Invoke gọi các hàm đã đăng ký nếu có người nghe.
        public static void RaiseBattery(float current, float max) => BatteryChanged?.Invoke(current, max);
        // Phân biệt bụi dư dùng vẽ thanh tiến độ với toàn bộ lượng vừa nhặt dùng cộng điểm cuối ván.
        public static void RaiseDust(int current, int needed) => DustChanged?.Invoke(current, needed);
        public static void RaiseDustCollected(int amount) => DustCollected?.Invoke(amount);  // Gửi số mới nhặt để tính điểm.
        public static void RaiseDockEngaged() => DockEngaged?.Invoke();  // Báo vừa chạm đế, phát âm và lời thoại.
        // Mỗi lần tăng cấp thêm một lượt chọn thẻ.
        public static void RaisePlayerLevel(int level) => PlayerLevelChanged?.Invoke(level);
        public static void RaiseWeapons() => WeaponsChanged?.Invoke();  // Báo HUD đọc lại danh sách vũ khí.
        public static void RaiseWon() => Won?.Invoke();  // Hiện kết quả thắng và phát nhạc thắng.
        public static void RaiseLost() => Lost?.Invoke();  // Hiện kết quả thua khi hết pin.
        // BossPhase bắt đầu pha chiến đấu. BossSpawned mang máu tối đa khi đã tạo boss.
        // BossHealthChanged cập nhật thanh máu sau mỗi đòn.
        public static void RaiseBossPhase() => BossPhase?.Invoke();
        // Cập nhật chỉ số phòng và tên hiển thị.
        public static void RaiseLevelChanged(int index, string name) => LevelChanged?.Invoke(index, name);
        public static void RaiseBossSpawned(float max) => BossSpawned?.Invoke(max);
        public static void RaiseBossHealth(float current, float max) => BossHealthChanged?.Invoke(current, max);
        public static void RaisePlayerHurt() => PlayerHurt?.Invoke();  // Chỉ báo khi robot đã nhận sát thương.
        public static void RaiseShot() => Shot?.Invoke();  // Mỗi loạt bắn phát một tiếng.
        // Báo loại vật phẩm để xử lý âm thanh khi nhặt.
        public static void RaisePowerUp(PowerUpKind kind) => PowerUpCollected?.Invoke(kind);
    }
}
