using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Mỗi vệt nước ở lại sàn khi robot đi tiếp. Quái đứng trong vùng sẽ chịu sát thương đến khi vệt hết hạn.
    /// </summary>
    public class TrailPatch : MonoBehaviour
    {
        int enemyMask;  // Chỉ tìm collider trên lớp Enemy.
        float dps;  // Tốc độ mất máu của mục tiêu trong vệt.
        float radius;  // Bán kính hình tròn dùng để dò địch.
        float dieAt;  // Thời điểm thu vệt về theo Time.time.
        GameObjectPool pool;  // Nơi nhận lại vệt sau khi hết hạn.
        SpriteRenderer surface;  // Bộ vẽ ảnh nước trên sàn.
        Color surfaceColor;  // Màu và alpha ban đầu của prefab.
        float duration;  // Tổng số giây tồn tại để tính mốc bắt đầu mờ.

        // Lưu màu khi vừa khởi tạo để mỗi lần Init có thể trả vệt về độ đục ban đầu.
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

        // Bỏ qua khi game dừng. Trong lúc chơi, cập nhật hình, gây sát thương vùng rồi kiểm tra lúc thu hồi.
        void Update()
        {
            if (Time.deltaTime <= 0f) return;

            if (surface != null)
            {
                var color = surfaceColor;
                // Vệt giữ nguyên độ đục trong 75% thời gian đầu, mờ dần ở 25% cuối.
                // Mẫu số tối thiểu 0,01 tránh chia cho 0.
                float remaining = Mathf.Max(0f, dieAt - Time.time);
                color.a *= Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration * 0.25f));
                surface.color = color;
            }
            // Độ mờ chỉ ảnh hưởng hình vẽ.
            // Bán kính và sát thương mỗi giây được giữ nguyên trong suốt thời gian tồn tại.
            float damage = dps * Time.deltaTime;
            var hits = Physics2D.OverlapCircleAll(transform.position, radius, enemyMask);
            foreach (var h in hits)
            {
                var target = h.GetComponent<IDamageable>();
                if (target != null) target.TakeDamage(damage);
            }
            if (Time.time >= dieAt) Recycle();
        }

        // Hết hạn thì trả về pool. Nếu thử một vệt độc lập thì chỉ tắt đối tượng.
        void Recycle()
        {
            if (pool != null) pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
