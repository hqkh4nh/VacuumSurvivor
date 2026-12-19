namespace VacuumSurvivor
{
    /// <summary>
    /// Mô hình pin độc lập với Unity.
    /// Giữ Current trong khoảng từ 0 đến Max sau khi hao pin, trúng đòn hoặc sạc.
    /// </summary>
    public class BatteryModel
    {
        public float Max { get; private set; }  // Dung lượng tối đa sau nâng cấp.
        public float Current { get; private set; }  // Lượng điện còn lại trong khoảng 0 đến Max.

        // Khởi tạo pin đầy. Cùng một giá trị max được dùng cho sức chứa và mức pin ban đầu.
        public BatteryModel(float max)
        {
            Max = max;
            Current = max;
        }

        public bool IsDead => Current <= 0f;  // Cạn pin là điều kiện thua ván.

        // Nhân tốc độ với số giây dt để tổng lượng pin hao không phụ thuộc số khung hình.
        public void Tick(float dt, float drainPerSec) => Current = Clamp(Current - drainPerSec * dt);

        // Trừ một lần đúng lượng sát thương của đòn đánh.
        public void Damage(float amount) => Current = Clamp(Current - amount);

        // Sạc liên tục theo giây. Ví dụ 10 đơn vị/giây trong dt = 0,2 giây cộng được 2 đơn vị.
        public void Charge(float dt, float perSec) => Current = Clamp(Current + perSec * dt);

        // Đưa lượng hiện tại về đúng dung lượng, kể cả phần tăng thêm từ nâng cấp.
        public void RechargeFull() => Current = Max;

        // Nhặt pin cộng một lượng cố định, độc lập với tốc độ khung hình.
        public void Add(float amount) => Current = Clamp(Current + amount);

        // Nâng dung lượng có thể bù thêm đúng phần vừa tăng.
        // Ví dụ 60/100 thêm 20 thành 80/120 nếu healAdded bật.
        public void AddMax(float amount, bool healAdded)
        {
            Max += amount;
            Current = Clamp(healAdded ? Current + amount : Current);
        }

        // Chặn cả hai đầu để không âm pin hoặc sạc vượt sức chứa.
        float Clamp(float v) => v < 0f ? 0f : (v > Max ? Max : v);
    }
}
