namespace VacuumSurvivor
{
    /// Mô hình pin độc lập với Unity. Giữ Current trong khoảng từ 0 đến Max sau khi hao pin, trúng đòn hoặc sạc.
    public class BatteryModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }

        public BatteryModel(float max)
        {
            Max = max;
            Current = max;
        }

        public bool IsDead => Current <= 0f;

        // Nhân tốc độ với số giây dt để tổng lượng pin hao không phụ thuộc số khung hình.
        public void Tick(float dt, float drainPerSec) => Current = Clamp(Current - drainPerSec * dt);

        public void Damage(float amount) => Current = Clamp(Current - amount);

        public void Charge(float dt, float perSec) => Current = Clamp(Current + perSec * dt);

        public void RechargeFull() => Current = Max;

        public void Add(float amount) => Current = Clamp(Current + amount);

        // Nâng dung lượng có thể bù thêm đúng phần vừa tăng. Ví dụ 60/100 thêm 20 thành 80/120 nếu healAdded bật.
        public void AddMax(float amount, bool healAdded)
        {
            Max += amount;
            Current = Clamp(healAdded ? Current + amount : Current);
        }

        float Clamp(float v) => v < 0f ? 0f : (v > Max ? Max : v);
    }
}
