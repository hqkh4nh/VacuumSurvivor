namespace VacuumSurvivor
{
    /// <summary>
    /// Máu riêng của một quái. Khi sát thương lớn hơn máu còn lại, giữ Current ở 0 để thanh máu không âm.
    /// </summary>
    public class Health
    {
        public float Max { get; private set; }  // Máu đầy của một quái, dùng để tính tỉ lệ cho boss.
        public float Current { get; private set; }  // Máu còn lại sau các lần bị đánh.

        // Sao chép giá trị ban đầu từ cấu hình để mỗi cá thể có máu riêng.
        public Health(float max)
        {
            Max = max;
            Current = max;
        }

        public bool IsDead => Current <= 0f;  // Hết máu là điều kiện để EnemyBase xử lý chết.

        // Trừ amount rồi chặn dưới tại 0 để đòn mạnh hơn lượng máu còn lại không làm HUD hiển thị số âm.
        public void Damage(float amount)
        {
            Current -= amount;
            if (Current < 0f) Current = 0f;
        }
    }
}
