using UnityEngine;

namespace VacuumSurvivor
{
    /// Mỗi vệt nước ở lại sàn khi robot đi tiếp. Quái đứng trong vùng sẽ chịu sát thương đến khi vệt hết hạn.
    public class TrailPatch : MonoBehaviour
    {
        int enemyMask;
        float dps;
        float radius;
        float dieAt;
        GameObjectPool pool;
        SpriteRenderer surface;
        Color surfaceColor;
        float duration;

        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            surface = GetComponent<SpriteRenderer>();
            if (surface != null) surfaceColor = surface.color;
        }

        // Khởi tạo lại khi lấy từ pool. Tham số width ở đây được dùng làm bán kính kiểm tra va chạm.
        public void Init(float dps, float lifetime, float width, GameObjectPool owner)
        {
            this.dps = dps;
            radius = width;
            pool = owner;
            duration = lifetime;
            dieAt = Time.time + lifetime;
            if (surface != null) surface.color = surfaceColor;
            transform.localScale = Vector3.one * (width * 2f);
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return;

            if (surface != null)
            {
                var color = surfaceColor;
                float remaining = Mathf.Max(0f, dieAt - Time.time);
                color.a *= Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration * 0.25f));
                surface.color = color;
            }
            // Độ mờ chỉ ảnh hưởng hình vẽ. Bán kính và sát thương mỗi giây được giữ nguyên trong suốt thời gian tồn tại.
            float damage = dps * Time.deltaTime;
            var hits = Physics2D.OverlapCircleAll(transform.position, radius, enemyMask);
            foreach (var h in hits)
            {
                var target = h.GetComponent<IDamageable>();
                if (target != null) target.TakeDamage(damage);
            }
            if (Time.time >= dieAt) Recycle();
        }

        void Recycle()
        {
            if (pool != null) pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
