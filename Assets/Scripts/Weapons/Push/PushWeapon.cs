using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Còi báo động đẩy quái ra khỏi robot và gây sát thương tức thời mỗi lần hết thời gian hồi.
    /// </summary>
    public class PushWeapon : WeaponBase
    {
        [SerializeField] Transform ring;  // Tâm vẽ hiệu ứng xung quanh robot.
        [SerializeField] float[] damage = { 5f, 8f, 10f, 12f, 15f };  // Máu mất ở mỗi lần trúng sóng.
        [SerializeField] float[] knockback = { 4f, 5f, 5.5f, 6f, 7f };  // Độ lớn xung lực theo từng cấp.
        [SerializeField] float[] cycle = { 12f, 11f, 10f, 9f, 8f };  // Thời gian hồi còi, tính bằng giây.
        [SerializeField] float[] radius = { 4f, 4.5f, 5f, 5.5f, 6f };  // Bán kính tác động theo cấp.
        [SerializeField] float pulseTime = 0.7f;  // Thời gian sóng lan ra trên màn hình, độc lập với hồi chiêu.

        // Ring được gán lúc dựng scene, Kind nhận dạng còi trong WeaponManager.
        public Transform Ring { get => ring; set => ring = value; }
        public override WeaponKind Kind => WeaponKind.Push;

        int enemyMask;  // Chỉ áp dụng đòn cho lớp Enemy.
        float cooldownLeft;  // Số giây chờ trước khi đẩy tiếp.
        float pulseLeft;  // Thời gian còn vẽ sóng hiện tại.
        float pulseRadius;  // Bán kính ghi nhớ tại thời điểm phát còi.
        SpriteRenderer ringRenderer;  // Bộ vẽ nền có sẵn trên vòng.
        Color ringColor;  // Màu mặc định để tính độ mờ từng khung.
        HornPulseEffect pulseEffect;  // Bộ vẽ cung sóng và các vệt lóe thay cho vòng đơn.

        // Giữ tham chiếu nền, tắt hình vòng mặc định và chuẩn bị HornPulseEffect cho các lần phát còi.
        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            if (ring != null)
            {
                ringRenderer = ring.GetComponent<SpriteRenderer>();
                if (ringRenderer != null)
                {
                    ringColor = ringRenderer.color;
                    ringRenderer.enabled = false;
                }
                pulseEffect = ring.GetComponent<HornPulseEffect>();
                if (pulseEffect == null) pulseEffect = ring.gameObject.AddComponent<HornPulseEffect>();
            }
        }

        // Cập nhật hình xung đang lan và xét thời điểm phát kế tiếp. Mỗi lần phát chỉ quét địch một lượt.
        void Update()
        {
            if (!CanFire)
            {
                if (ring != null) ring.gameObject.SetActive(false);
                return;
            }

            PushTuning t = PushStats.For(damage, knockback, cycle, radius, Level);
            AnimatePulse(t.Radius);

            cooldownLeft -= Time.deltaTime;
            if (cooldownLeft > 0f) return;
            cooldownLeft = t.Cycle;

            // Xét toàn bộ bán kính ngay lúc phát còi. Mỗi quái nhận một xung lực theo hướng từ robot ra ngoài.
            var hits = Physics2D.OverlapCircleAll(transform.position, t.Radius, enemyMask);
            foreach (var h in hits)
            {
                // away hướng từ robot ra ngoài.
                // Impulse tạo xung lực tức thời, còn IDamageable nhận sát thương riêng.
                Vector2 away = ((Vector2)h.transform.position - (Vector2)transform.position).normalized;
                var rb = h.attachedRigidbody;
                if (rb != null) rb.AddForce(away * t.Knockback, ForceMode2D.Impulse);
                var target = h.GetComponent<IDamageable>();
                if (target != null) target.TakeDamage(t.Damage);
            }
            pulseLeft = pulseTime;
            pulseRadius = t.Radius;
        }

        // Vòng lan dần chỉ là hình ảnh. k tăng từ 0 đến 1 để mở rộng đường kính và làm mờ dần.
        void AnimatePulse(float maxRadius)
        {
            if (ring == null) return;
            if (pulseLeft <= 0f) { ring.gameObject.SetActive(false); return; }
            pulseLeft -= Time.deltaTime;
            // Khi pulseLeft giảm, k tăng từ 0 đến 1. Kích thước sóng bằng đường kính cuối nhân k.
            float k = Mathf.Clamp01(1f - (pulseLeft / pulseTime));
            ring.gameObject.SetActive(true);
            ring.localScale = Vector3.one * (pulseRadius * 2f * k);
            if (pulseEffect != null) pulseEffect.Render(pulseRadius, k);
            if (ringRenderer != null)
            {
                var color = ringColor;
                color.a *= 1f - k;
                ringRenderer.color = color;
            }
        }

        // Ẩn cả hiệu ứng nếu script bị tắt giữa một xung.
        void OnDisable()
        {
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }
}
