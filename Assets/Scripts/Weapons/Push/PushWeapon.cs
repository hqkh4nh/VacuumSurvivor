using UnityEngine;

namespace VacuumSurvivor
{
    /// Còi báo động đẩy quái ra khỏi robot và gây sát thương tức thời mỗi lần hết thời gian hồi.
    public class PushWeapon : WeaponBase
    {
        [SerializeField] Transform ring;
        [SerializeField] float[] damage = { 5f, 8f, 10f, 12f, 15f };
        [SerializeField] float[] knockback = { 4f, 5f, 5.5f, 6f, 7f };
        [SerializeField] float[] cycle = { 12f, 11f, 10f, 9f, 8f };
        [SerializeField] float[] radius = { 4f, 4.5f, 5f, 5.5f, 6f };
        [SerializeField] float pulseTime = 0.7f;

        public Transform Ring { get => ring; set => ring = value; }
        public override WeaponKind Kind => WeaponKind.Push;

        int enemyMask;
        float cooldownLeft;
        float pulseLeft;
        float pulseRadius;
        SpriteRenderer ringRenderer;
        Color ringColor;
        HornPulseEffect pulseEffect;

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

        void OnDisable()
        {
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }
}
