using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Lực hút gây sát thương liên tục trong vòng quanh robot.
    /// PlayerMagnet phụ trách kéo các hạt bụi nhặt được.
    /// </summary>
    public class SuctionWeapon : WeaponBase
    {
        [SerializeField] Transform ring;  // Đối tượng hình tròn chứa các dòng hút.
        [SerializeField] float damageMultiplier = 1f;  // Hệ số tăng sát thương từ nâng cấp, 1 là giữ nguyên.

        public float Overdrive { get; set; } = 1f;  // Đế điều chỉnh đồng thời sát thương và bán kính.
        // Nâng sát thương mà vẫn giữ tầm tác dụng cũ.
        public float DamageMultiplier { get => damageMultiplier; set => damageMultiplier = value; }
        public Transform Ring { get => ring; set => ring = value; }  // Công cụ dựng scene gán hình vòng qua thuộc tính này.
        public override WeaponKind Kind => WeaponKind.Suction;  // Mã dùng để tìm ô lực hút trên HUD.

        int enemyMask;  // Chỉ truy vấn collider thuộc lớp Enemy.
        SpriteRenderer ringRenderer;  // Thành phần vẽ nền vòng tròn.
        Color ringColor;  // Màu nền gốc trước khi điều chỉnh độ đục.
        SuctionFlowEffect flowEffect;  // Các đường xoáy và hạt chuyển động vào tâm.

        // Cấp sẵn lực hút đầu ván, đọc màu từ prefab và gắn thêm bộ vẽ chuyển động nếu chưa có.
        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            Owned = true;  // Robot có lực hút ngay từ đầu lượt.
            if (ring != null)
            {
                ringRenderer = ring.GetComponent<SpriteRenderer>();
                if (ringRenderer != null) ringColor = ringRenderer.color;
                flowEffect = ring.GetComponent<SuctionFlowEffect>();
                if (flowEffect == null) flowEffect = ring.gameObject.AddComponent<SuctionFlowEffect>();
            }
        }

        // Khi chưa đủ điều kiện đánh thì ẩn vùng hút.
        // Khi hoạt động, vòng vẽ và vùng gây sát thương dùng cùng bán kính.
        void Update()
        {
            if (!CanFire)
            {
                if (ring != null) ring.gameObject.SetActive(false);
                return;
            }

            // Tính một bộ thông số chung cho hình hiển thị và
            // truy vấn vật lý, kể cả khi đang đứng trên đế sạc.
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
                // Hệ số 1,5 khi đang sạc chỉ làm sáng hình. Dao động sin thay đổi độ đục để vòng hút có nhịp.
                float strength = Overdrive > 1f ? 1.5f : 1f;
                color.a = Mathf.Clamp01(ringColor.a * 0.32f * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.5f)) * strength);
                ringRenderer.color = color;
            }
            if (flowEffect != null) flowEffect.Render(t.Radius, Time.time, Overdrive);

            // Quy đổi sát thương mỗi giây sang từng khung hình.
            // Ví dụ 6 DPS trong 0,5 giây gây 3 sát thương nếu hệ số là 1.
            var hits = Physics2D.OverlapCircleAll(transform.position, t.Radius, enemyMask);
            // Ví dụ 10 sát thương mỗi giây, hệ số 1,2 và một khung
            // dài 0,02 giây sẽ trừ 0,24 máu cho mỗi lần trúng.
            float damage = t.Dps * damageMultiplier * Time.deltaTime;
            foreach (var h in hits)
            {
                var target = h.GetComponent<IDamageable>();
                if (target != null) target.TakeDamage(damage);
            }
        }

        // Ẩn luôn hình con khi ngừng chạy script để vòng không còn hiện lúc vũ khí bị tắt.
        void OnDisable()
        {
            if (ring != null) ring.gameObject.SetActive(false);
        }
    }
}
