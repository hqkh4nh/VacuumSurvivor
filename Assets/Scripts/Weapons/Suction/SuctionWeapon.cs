using UnityEngine;

namespace VacuumSurvivor
{
    /// Lực hút gây sát thương liên tục trong vòng quanh robot. PlayerMagnet phụ trách kéo các hạt bụi nhặt được.
    public class SuctionWeapon : WeaponBase
    {
        [SerializeField] Transform ring;
        [SerializeField] float damageMultiplier = 1f;

        public float Overdrive { get; set; } = 1f;
        public float DamageMultiplier { get => damageMultiplier; set => damageMultiplier = value; }
        public Transform Ring { get => ring; set => ring = value; }
        public override WeaponKind Kind => WeaponKind.Suction;

        int enemyMask;
        SpriteRenderer ringRenderer;
        Color ringColor;
        SuctionFlowEffect flowEffect;

        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            Owned = true;   // Robot có lực hút ngay từ đầu lượt.
            if (ring != null)
            {
                ringRenderer = ring.GetComponent<SpriteRenderer>();
                if (ringRenderer != null) ringColor = ringRenderer.color;
                flowEffect = ring.GetComponent<SuctionFlowEffect>();
                if (flowEffect == null) flowEffect = ring.gameObject.AddComponent<SuctionFlowEffect>();
            }
        }

        void Update()
        {
            if (!CanFire)
            {
                if (ring != null) ring.gameObject.SetActive(false);
                return;
            }

            // Tính một bộ thông số chung cho hình hiển thị và truy vấn vật lý, kể cả khi đang đứng trên đế sạc.
            SuctionTuning t = SuctionStats.For(data.dps, data.radius, Level, Overdrive);
            if (ring != null)
            {
                ring.gameObject.SetActive(true);
                // Hình vòng có đường kính gốc 1 nên cần nhân bán kính với 2 khi đặt kích thước.
                ring.localScale = Vector3.one * (t.Radius * 2f);
            }
            if (ringRenderer != null)
            {
                var color = ringColor;
                float strength = Overdrive > 1f ? 1.5f : 1f;
                color.a = Mathf.Clamp01(ringColor.a * 0.32f * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.5f)) * strength);
                ringRenderer.color = color;
            }
            if (flowEffect != null) flowEffect.Render(t.Radius, Time.time, Overdrive);

            // Quy đổi sát thương mỗi giây sang từng khung hình. Ví dụ 6 DPS trong 0,5 giây gây 3 sát thương nếu hệ số là 1.
            var hits = Physics2D.OverlapCircleAll(transform.position, t.Radius, enemyMask);
            float damage = t.Dps * damageMultiplier * Time.deltaTime;
            foreach (var h in hits)
            {
                var target = h.GetComponent<IDamageable>();
                if (target != null) target.TakeDamage(damage);
            }
        }

        void OnDisable()
        {
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }
}
