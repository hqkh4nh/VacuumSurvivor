using UnityEngine;

namespace VacuumSurvivor
{
    // Ba loại vật phẩm tức thời dùng chung một prefab.
    public enum PowerUpKind { Battery, Magnet, Bomb }

    /// <summary>
    /// Cùng một đối tượng có thể đổi loại ở lần xuất hiện sau. PowerUpSpawner truyền thông số vào Init.
    /// </summary>
    public class PowerUp : MonoBehaviour
    {
        [SerializeField] Sprite batterySprite;  // Hình pin dùng cho vật phẩm hồi năng lượng.
        [SerializeField] Sprite magnetSprite;  // Hình nam châm thu bụi.
        [SerializeField] Sprite bombSprite;  // Hình bom gây sát thương vùng.

        public GameObjectPool Pool { get; set; }  // Pool dùng chung cho ba loại vật phẩm.

        PowerUpKind kind;  // Loại tác dụng được chọn khi gọi Init.
        // batteryAmount tính bằng đơn vị pin. bombRadius và bombDamage quy định phạm vi và sát thương mỗi
        // mục tiêu. lifetime là số giây tồn tại, age là số giây đã trôi qua.
        float batteryAmount, bombRadius, bombDamage, lifetime, age;
        int enemyMask;  // Bộ lọc collider cho vụ nổ.
        SpriteRenderer art;  // Ảnh đổi theo loại vật phẩm ở mỗi lần tái sử dụng.
        Color signalColor;  // Màu nhịp sáng và hiệu ứng khi nhặt.

        // Tìm lớp địch và bộ vẽ một lần trước khi dùng lại vật phẩm nhiều lần.
        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            art = GetComponent<SpriteRenderer>();
        }

        // Đặt lại tuổi, màu và sprite theo loại mới để không giữ hình ảnh cũ trong pool.
        public void Init(PowerUpKind k, float battery, float radius, float damage, float life)
        {
            kind = k;
            batteryAmount = battery;
            bombRadius = radius;
            bombDamage = damage;
            lifetime = life;
            age = 0f;
            signalColor = k switch
            {
                PowerUpKind.Battery => BatteryColor.Green,
                PowerUpKind.Magnet => new Color(0.58f, 0.95f, 1f),
                _ => new Color(1f, 0.72f, 0.43f)
            };
            if (art != null)
            {
                art.color = Color.white;
                switch (k)
                {
                    case PowerUpKind.Battery: art.sprite = batterySprite; break;
                    case PowerUpKind.Magnet: art.sprite = magnetSprite; break;
                    case PowerUpKind.Bomb: art.sprite = bombSprite; break;
                }
            }
        }

        // Kiểm tra hết hạn trước khi vẽ. Trong 1,4 giây cuối, vật phẩm nhấp nháy nhanh hơn để báo sắp mất.
        void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Despawn();
                return;
            }
            if (art == null) return;

            // Biến cos từ khoảng âm 1 đến 1 về 0 đến 1 để pha màu. Trong 1,4 giây cuối vật phẩm còn nhấp nháy.
            float pulse = 0.5f + 0.5f * Mathf.Cos(age * 5f);
            var color = Color.Lerp(Color.white, signalColor, 0.38f * pulse);
            if (lifetime - age < 1.4f)
                color.a = Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Cos(age * 14f));
            art.color = color;
        }

        // Chỉ kích hoạt khi đối tượng đi vào có PlayerStats. Áp dụng xong mới phát hiệu ứng và thu hồi.
        void OnTriggerEnter2D(Collider2D other)
        {
            var stats = other.GetComponent<PlayerStats>();
            if (stats == null) return;
            Apply(stats);
            WorldFeedback.Pickup(transform.position, signalColor);
            GameEvents.RaisePowerUp(kind);
            Despawn();
        }

        // stats thuộc về robot vừa chạm vật phẩm. Chỉ áp dụng một hiệu ứng theo kind rồi thu hồi vật phẩm.
        void Apply(PlayerStats stats)
        {
            switch (kind)
            {
                case PowerUpKind.Battery:
                    stats.AddBattery(batteryAmount);
                    break;
                // Nam châm nhặt ngay mọi hạt đang hoạt động, khác phím E chỉ mở rộng phạm vi hút tạm thời.
                case PowerUpKind.Magnet:
                    foreach (var d in Object.FindObjectsByType<Dust>())
                    {
                        if (!d.gameObject.activeInHierarchy) continue;
                        stats.AddDust(d.Value);
                        d.ReturnToPool();
                    }
                    break;
                // Bom lấy tâm tại vật phẩm và chỉ gây sát thương cho mục tiêu thuộc lớp Enemy trong bán kính.
                case PowerUpKind.Bomb:
                    foreach (var h in Physics2D.OverlapCircleAll(transform.position, bombRadius, enemyMask))
                    {
                        var target = h.GetComponent<IDamageable>();
                        if (target != null) target.TakeDamage(bombDamage);
                    }
                    break;
            }
        }

        // Đã nhặt hoặc hết thời hạn đều dùng chung đường thu hồi để có thể lấy lại từ pool.
        void Despawn()
        {
            if (Pool != null) Pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
