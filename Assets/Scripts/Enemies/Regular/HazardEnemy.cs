using UnityEngine;

namespace VacuumSurvivor
{
    /// Chướng ngại đứng yên. LEGO có thể tự hết hạn, vũng nước có máu và có thể bị đánh tan.
    public class HazardEnemy : EnemyBase
    {
        float dieAt;

        protected override bool RecycleWhenFar => false;

        protected override void OnEnable()
        {
            base.OnEnable();
            // Mốc 0 nghĩa là không tự hết hạn. Hết giờ thì trả về pool trực tiếp để không tính là hạ quái.
            dieAt = data.lifetime > 0f ? Time.time + data.lifetime : 0f;
        }

        protected override void Move()
        {
            rb.linearVelocity = Vector2.zero;
            if (dieAt > 0f && Time.time >= dieAt) ReturnToPool();
        }

        public override void TakeDamage(float amount)
        {
            if (data.indestructible) return;   // LEGO miễn sát thương.
            health.Damage(amount);
            if (health.IsDead) Die();          // Vũng nước cạn máu thì xử lý như quái bị hạ.
        }
    }
}
