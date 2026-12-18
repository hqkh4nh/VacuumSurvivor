using UnityEngine;

namespace VacuumSurvivor
{
    /// Lớp cha của quái và boss. Xử lý máu, phản hồi trúng đòn và va chạm, còn từng lớp con cài đặt Move.
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [SerializeField] protected EnemyData data;
        [SerializeField] float knockback = 2f;

        /// Báo vị trí chết và lượng bụi. RunTracker đếm số quái bị hạ, DustSpawner tạo bụi ở đó.
        public static event System.Action<Vector2, int> EnemyDied;

        /// Báo trả quái cho pool để EnemySpawner giảm số đang hoạt động, kể cả khi chướng ngại tự hết hạn.
        public static event System.Action<EnemyBase> EnemyReturned;

        /// EnemySpawner gán hàm tạo quái theo EnemyData để quái tách đôi và boss dùng lại đúng pool.
        public static System.Func<EnemyData, Vector2, GameObject> SpawnRequest;

        public EnemyData Data { get => data; set => data = value; }
        public GameObjectPool Pool { get; set; }

        protected Health health;
        protected Rigidbody2D rb;
        protected SpriteRenderer sr;
        protected Transform player;

        float flashUntil;
        float nextSpark;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
        }

        // OnEnable chạy lại mỗi lần lấy quái từ pool, nên khởi tạo lại máu và màu tại đây.
        protected virtual void OnEnable()
        {
            flashUntil = 0f;
            nextSpark = 0f;
            health = new Health(data.maxHealth);
            player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            sr.color = data.bodyColor;
        }

        void FixedUpdate()
        {
            if (player == null && GameManager.Instance != null) player = GameManager.Instance.Player;
            // Khi scene thiếu RoomBounds, kéo quái thường ở xa hơn 30 đơn vị về cách robot 8 đơn vị. 900 là 30 bình phương.
            if (RoomBounds.Instance == null && RecycleWhenFar && player != null && ((Vector2)player.position - rb.position).sqrMagnitude > 900f)
                rb.position = (Vector2)player.position + Random.insideUnitCircle.normalized * 8f;
            Move();
            if (RoomBounds.Instance != null) RoomBounds.Instance.Constrain(rb);
        }

        void Update()
        {
            if (flashUntil > 0f && Time.time >= flashUntil)
            {
                sr.color = data.bodyColor;
                flashUntil = 0f;
            }
        }

        protected abstract void Move();

        /// Boss và chướng ngại có thể ghi đè để không bị kéo về gần robot.
        protected virtual bool RecycleWhenFar => true;

        // Trừ máu trước khi xét chết. Màu lóe và lực đẩy là phản hồi của lần trúng đòn.
        public virtual void TakeDamage(float amount)
        {
            health.Damage(amount);
            sr.color = data.hitFlashColor;
            flashUntil = Time.time + 0.1f;
            Vector2 away = Vector2.right;
            if (player != null)
            {
                away = ((Vector2)transform.position - (Vector2)player.position).normalized;
                rb.AddForce(away * knockback, ForceMode2D.Impulse);
            }

            // Giới hạn tần suất hiệu ứng tia lửa khi bị hút liên tục, vẫn cho hiện ở đòn kết liễu.
            if (amount > 0f && (health.IsDead || Time.time >= nextSpark))
            {
                nextSpark = Time.time + 0.24f;
                WorldFeedback.Hit(transform.position, away, Color.white, health.IsDead ? 1.05f : 0.65f);
            }
            if (health.IsDead) Die();
        }

        // Phát sự kiện chết trước khi tắt đối tượng. Thu hồi đơn thuần qua ReturnToPool sẽ bỏ qua bước tính điểm.
        protected virtual void Die()
        {
            EnemyDied?.Invoke(transform.position, data.dustValue);
            ReturnToPool();
        }

        protected void ReturnToPool()
        {
            if (Pool != null)
            {
                Pool.Return(gameObject);
                EnemyReturned?.Invoke(this);
            }
            else gameObject.SetActive(false);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            var ps = collision.collider.GetComponent<PlayerStats>();
            if (ps != null)
            {
                ps.TakeContactDamage(data.contactDamage);
                OnContactPlayer(ps);
            }
        }

        /// Gọi sau bước xét sát thương tiếp xúc ở mỗi nhịp còn va chạm. Dây sạc dùng hàm này để giữ chân robot.
        protected virtual void OnContactPlayer(PlayerStats stats) { }
    }
}
