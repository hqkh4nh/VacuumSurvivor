using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Nối các phép tính trong BatteryModel và LevelProgress với game. Công bố kết quả qua GameEvents.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        // Các giá trị SerializeField là mặc định.
        // Khi kiểm tra một lượt cụ thể, xem giá trị lưu trên robot trong Inspector.
        [SerializeField] float maxBattery = 100f;
        [SerializeField] float drainPerSecond = 0.25f;  // Nếu chỉ hao tự nhiên, 100 pin dùng được 100 / 0,25 = 400 giây.
        [SerializeField] float invulnerability = 0.4f;  // Số giây miễn sát thương sau một lần trúng đòn.

        BatteryModel battery;  // Mô hình giữ lượng pin thực và giới hạn pin.
        PlayerController controller;  // Kiểm tra robot có đang lướt để miễn sát thương tiếp xúc.
        float lastHitTime = -999f;  // Đặt lần trúng trước ở quá khứ để lần va chạm đầu tiên có hiệu lực.

        public float Battery => battery.Current;  // Lượng pin còn lại theo đơn vị pin.
        public float MaxBattery => battery.Max;  // Dung lượng đã tính các lần nâng cấp.
        // Tỉ lệ từ 0 đến 1 cho đèn báo. Tránh chia cho 0 khi thiếu dung lượng.
        public float Percent => battery.Max > 0f ? battery.Current / battery.Max : 0f;

        readonly LevelProgress progress = new LevelProgress();  // Lưu cấp và phần bụi còn lại sau khi lên cấp.
        public int Level => progress.Level;  // Cấp hiện tại của robot.
        public int Dust => progress.Dust;  // Bụi dư tính cho lần nâng cấp tới.
        public int DustForNext => progress.DustForNext;  // Mức cần đạt ở cấp hiện tại.

        // Khởi tạo pin đầy theo maxBattery của Inspector trước khi Start gửi dữ liệu đến giao diện.
        void Awake()
        {
            battery = new BatteryModel(maxBattery);
            controller = GetComponent<PlayerController>();
        }

        // Phát số liệu ban đầu sau khi các thành phần giao diện đã có cơ hội đăng ký sự kiện.
        void Start()
        {
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            GameEvents.RaiseDust(progress.Dust, progress.DustForNext);
        }

        // Pin cũng là máu. Hao hụt tự nhiên và sát thương đều có thể dẫn đến Lose khi pin cạn.
        void Update()
        {
            if (!GameManager.IsPlaying) return;
            // Phím demo 3 ngăn hao pin. Vẫn gửi sự kiện để HUD
            // đổi nhãn GOD MODE ngay cả khi số pin giữ nguyên.
            if (!GameManager.GodMode) battery.Tick(Time.deltaTime, drainPerSecond);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            if (battery.IsDead) Die();
        }

        // Điểm gọi đơn giản cho kẻ địch chỉ cần gây sát thương,
        // không cần biết đòn có được chấp nhận hay không.
        public void TakeContactDamage(float amount) => TryTakeContactDamage(amount);

        // Trả false nếu trận đã dừng, đang bất tử, đang lướt hoặc còn thời gian miễn sát thương.
        // Boss mèo dùng kết quả để xét đẩy lùi.
        internal bool TryTakeContactDamage(float amount)
        {
            if (!GameManager.IsPlaying || GameManager.GodMode || (controller != null && controller.IsDashing) ||
                Time.time - lastHitTime < invulnerability) return false;
            lastHitTime = Time.time;
            battery.Damage(amount);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            GameEvents.RaisePlayerHurt();
            WorldFeedback.Hit(transform.position, Vector2.up, new Color(1f, 0.64f, 0.55f), 1.25f);
            if (battery.IsDead) Die();
            return true;
        }

        // Đế sạc truyền tốc độ mỗi giây, còn AddBattery bên dưới nhận lượng pin cộng ngay một lần.
        public void Charge(float perSecond)
        {
            battery.Charge(Time.deltaTime, perSecond);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        // Sạc đầy khi chuyển phòng hoặc dùng phím demo 2. Dung lượng tối đa vẫn giữ nguyên.
        public void RechargeFull()
        {
            battery.RechargeFull();
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        // Cộng ngay amount đơn vị và thông báo giá trị sau khi đã giới hạn vào dung lượng.
        public void AddBattery(float amount)
        {
            battery.Add(amount);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        // Tham số true yêu cầu cộng cả vào pin hiện tại. Ví dụ 60/100 tăng thêm 20 thành 80/120.
        public void AddMaxBattery(float amount)
        {
            battery.AddMax(amount, true);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        // Ví dụ nhặt 25 từ cấp 1 sẽ tiêu 9 rồi 13, còn 3. RunTracker nhận 25, HUD hiển thị 3.
        public void AddDust(int amount)
        {
            if (amount <= 0) return;
            int gained = progress.AddDust(amount);
            GameEvents.RaiseDustCollected(amount);
            GameEvents.RaiseDust(progress.Dust, progress.DustForNext);
            // Mỗi lần phát tạo một lượt chọn. Các lần cùng gửi cấp cuối cùng sau khi cộng bụi.
            for (int i = 0; i < gained; i++) GameEvents.RaisePlayerLevel(progress.Level);
        }

        // Giao việc kết thúc ván và thông báo thua cho GameManager khi pin chạm 0.
        void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.Lose();
        }
    }
}
