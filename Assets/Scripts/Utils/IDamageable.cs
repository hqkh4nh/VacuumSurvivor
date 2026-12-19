namespace VacuumSurvivor
{
    // Vũ khí gọi TakeDamage qua giao diện chung này để có thể đánh cả quái thường và boss.
    public interface IDamageable
    {
        // amount là lượng sát thương của lần đánh. Mỗi loại mục tiêu tự quyết định cách trừ máu và phản hồi.
        void TakeDamage(float amount);
    }
}
