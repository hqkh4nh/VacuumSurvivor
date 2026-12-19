using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>Chướng ngại đứng yên. LEGO có thể tự hết hạn, vũng nước có máu và có thể bị đánh tan.</summary>
    public class HazardEnemy : EnemyBase
    {
        float dieAt;  // Thời điểm tự thu hồi. Giá trị 0 dành cho vật tồn tại lâu dài.

        // Giữ chướng ngại ở nơi sinh ngay cả khi robot đã đi xa trong scene không giới hạn.
        protected override bool RecycleWhenFar => false;

        // Gọi khởi tạo chung để khôi phục máu và màu rồi tính lại hạn dùng từ lúc bật.
        protected override void OnEnable()
        {
            base.OnEnable();
            // Mốc 0 nghĩa là không tự hết hạn. Hết giờ thì trả về pool trực tiếp để không tính là hạ quái.
            dieAt = data.lifetime > 0f ? Time.time + data.lifetime : 0f;
        }

        // Đứng yên và tự thu hồi nếu hết thời gian. Đi theo đường này sẽ không phát sự kiện hạ quái.
        protected override void Move()
        {
            rb.linearVelocity = Vector2.zero;
            if (dieAt > 0f && Time.time >= dieAt) ReturnToPool();
        }

        // Chỉ vật có thể phá mới mất máu. Khi cạn máu thì xử lý chết theo lớp cha.
        public override void TakeDamage(float amount)
        {
            if (data.indestructible) return;  // LEGO miễn sát thương.
            health.Damage(amount);
            if (health.IsDead) Die();  // Vũng nước cạn máu thì xử lý như quái bị hạ.
        }
    }
}
