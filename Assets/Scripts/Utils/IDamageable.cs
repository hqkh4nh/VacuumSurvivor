namespace VacuumSurvivor
{
    // Vũ khí gọi TakeDamage qua giao diện chung này để có thể đánh cả quái thường và boss.
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}
