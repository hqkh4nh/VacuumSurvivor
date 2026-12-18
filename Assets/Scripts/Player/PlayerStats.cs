using UnityEngine;

namespace VacuumSurvivor
{
    /// Nối các phép tính trong BatteryModel và LevelProgress với game. Công bố kết quả qua GameEvents.
    public class PlayerStats : MonoBehaviour
    {
        // Các giá trị SerializeField là mặc định. Khi kiểm tra một lượt cụ thể, xem giá trị lưu trên robot trong Inspector.
        [SerializeField] float maxBattery = 100f;
        [SerializeField] float drainPerSecond = 0.25f;  // Nếu chỉ hao tự nhiên, 100 pin dùng được 100 / 0,25 = 400 giây.
        [SerializeField] float invulnerability = 0.4f;  // Thời gian miễn sát thương tiếp xúc sau mỗi lần trúng đòn, tính bằng giây.

        BatteryModel battery;
        PlayerController controller;
        float lastHitTime = -999f;  // Đặt lần trúng trước ở quá khứ để lần va chạm đầu tiên có hiệu lực.

        public float Battery => battery.Current;
        public float MaxBattery => battery.Max;
        public float Percent => battery.Max > 0f ? battery.Current / battery.Max : 0f;

        readonly LevelProgress progress = new LevelProgress();
        public int Level => progress.Level;
        public int Dust => progress.Dust;
        public int DustForNext => progress.DustForNext;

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
            battery.Tick(Time.deltaTime, drainPerSecond);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            if (battery.IsDead) Die();
        }

        public void TakeContactDamage(float amount) => TryTakeContactDamage(amount);

        // Trả false nếu đang lướt hoặc còn miễn sát thương sau lần trúng trước. Boss mèo dùng kết quả để xét đẩy lùi.
        internal bool TryTakeContactDamage(float amount)
        {
            if (!GameManager.IsPlaying || (controller != null && controller.IsDashing) ||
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

        public void RechargeFull()
        {
            battery.RechargeFull();
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        public void AddBattery(float amount)
        {
            battery.Add(amount);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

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

        void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.Lose();
        }
    }
}
