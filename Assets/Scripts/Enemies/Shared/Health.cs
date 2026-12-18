namespace VacuumSurvivor
{
    /// Máu riêng của một quái. Khi sát thương lớn hơn máu còn lại, giữ Current ở 0 để thanh máu không âm.
    public class Health
    {
        public float Max { get; private set; }
        public float Current { get; private set; }

        public Health(float max)
        {
            Max = max;
            Current = max;
        }

        public bool IsDead => Current <= 0f;

        public void Damage(float amount)
        {
            Current -= amount;
            if (Current < 0f) Current = 0f;
        }
    }
}
