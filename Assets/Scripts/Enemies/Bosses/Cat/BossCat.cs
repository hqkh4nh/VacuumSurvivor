using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Boss mèo dùng BossCatBrain để chọn hành vi. Lớp này thực hiện di chuyển, gọi cục tóc và đánh robot.
    /// </summary>
    public class BossCat : EnemyBase
    {
        [SerializeField] EnemyData hairballData;  // Loại quái được sinh tại vị trí mèo khi rụng tóc.
        // Mặc định mèo bắt đầu báo đòn trong tầm 3.
        // Nếu sau 0,7 giây vẫn trúng, robot mất 15 pin và bị đẩy tối đa 6 đơn vị.
        [SerializeField] float slapRange = 3f;
        [SerializeField] float slapKnockback = 6f;  // Quãng đẩy tối đa trước khi xét tường.
        [SerializeField] float slapDamage = 15f;  // Số pin trừ cho một cú tát được chấp nhận.
        [SerializeField] float windup = 0.7f;  // Khoảng báo đòn tính bằng giây.
        // Khi mèo nổi giận, thời gian giữa hai lần rụng tóc giảm từ 3 xuống 2 giây.
        [SerializeField] float shedInterval = 3f;
        [SerializeField] float enragedShedInterval = 2f;  // Khoảng rụng tóc khi dưới ngưỡng máu.
        [SerializeField] float slapCooldown = 6f;  // Số giây cần hồi trước lần báo tát sau.
        [SerializeField] float roamRadius = 6f;  // Bán kính chọn đích đi tuần quanh robot.
        [SerializeField] float arrivePause = 2f;  // Thời gian đứng nghỉ khi tới điểm đi tuần.
        [SerializeField] Color telegraphColor = new Color(0.9f, 0.3f, 0.3f);  // Màu báo cho người chơi biết mèo đang lấy đà.

        // Hai thuộc tính cho phép công cụ dựng prefab gán dữ
        // liệu quái con và màu báo mà vẫn giữ trường nội bộ.
        public EnemyData HairballData { get => hairballData; set => hairballData = value; }
        public Color TelegraphColor { get => telegraphColor; set => telegraphColor = value; }

        BossCatBrain brain;  // Tính quyết định theo máu, khoảng cách và thời gian.
        readonly RaycastHit2D[] slapObstructions = new RaycastHit2D[1];  // Bộ đệm cho vật cản đầu tiên trên đường bị đẩy.
        // Bit 0 có giá trị 1 tương ứng layer Default chứa vật cản.
        static readonly ContactFilter2D SlapWalls = new ContactFilter2D { useLayerMask = true, layerMask = 1 };
        Rigidbody2D playerRb;  // Thân vật lý của robot bị đẩy.
        Vector2 roamTarget;  // Điểm tiếp theo mèo sẽ đi tới.
        float pauseTimer;  // Số giây còn đứng nghỉ tại điểm vừa tới.
        bool wasTelegraphing;  // Nhận ra thời điểm bắt đầu và kết thúc báo đòn.
        BossPose pose;  // Lớp điều khiển hình con tách khỏi collider.
        float slapStarted;  // Mốc bắt đầu lấy đà theo đồng hồ vật lý.
        float slapReleased;  // Mốc vung chân để tính thời gian thu về.
        Vector2 slapDirection;  // Hướng chồm khi kết thúc lấy đà.
        float gait;  // Pha bước chân tính bằng radian.

        // Boss đi theo quyết định riêng, không đặt lại vị trí nếu ra xa người chơi.
        protected override bool RecycleWhenFar => false;

        // Khởi tạo lại trạng thái của boss trước khi báo máu tối đa và máu hiện tại cho HUD.
        protected override void OnEnable()
        {
            base.OnEnable();
            brain = new BossCatBrain(shedInterval, enragedShedInterval, slapCooldown, slapRange, windup);
            pauseTimer = 0f;
            wasTelegraphing = false;
            slapReleased = float.NegativeInfinity;
            gait = 0f;
            pose ??= new BossPose(sr);
            pose.Apply(Vector2.zero, Vector2.one, 0f);
            PickRoamTarget();
            GameEvents.RaiseBossSpawned(data.maxHealth);
            GameEvents.RaiseBossHealth(health.Current, data.maxHealth);
        }

        // Mỗi bước lấy dt theo vật lý, dist theo khoảng cách tới robot và hpFraction theo máu còn lại.
        // Dùng 999 khi thiếu đích để tránh tát nhầm.
        protected override void Move()
        {
            float dt = Time.fixedDeltaTime;
            float dist = player != null ? Vector2.Distance(player.position, rb.position) : 999f;
            float hpFraction = data.maxHealth > 0f ? health.Current / data.maxHealth : 0f;

            // Một quyết định có thể vừa thả cục tóc vừa báo đòn. Chỉ SlapHit mới cho phép xử lý cú tát.
            var decision = brain.Tick(dt, dist, hpFraction);
            if (decision.Shed) Shed();
            if (decision.Telegraphing && !wasTelegraphing)
                slapStarted = Time.fixedTime;
            if (decision.Telegraphing && brain.Current == BossCatBrain.Phase.Roaming)
            {
                slapReleased = Time.fixedTime;
                slapDirection = player != null
                    ? ((Vector2)player.position - rb.position).normalized
                    : Vector2.down;
            }
            if (decision.SlapHit) Slap();
            ApplyTelegraph(decision.Telegraphing);

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toTarget = roamTarget - rb.position;
            // So bình phương khoảng cách với 0,09 tương đương đã cách đích không quá 0,3 đơn vị.
            if (toTarget.sqrMagnitude <= 0.09f)
            {
                pauseTimer = arrivePause;
                PickRoamTarget();
                rb.linearVelocity = Vector2.zero;
                return;
            }
            rb.linearVelocity = toTarget.normalized * (data.moveSpeed * decision.SpeedMult);
        }

        // Điều chỉnh hình con sau bước di chuyển để tạo dáng đi, chồm và vung chân mà không đổi collider.
        void LateUpdate()
        {
            float sinceSlap = Time.time - slapReleased;
            // Trong 0,24 giây sau cú tát, giảm dần độ chồm về 0 trước khi trở lại chuyển động đi bộ.
            if (sinceSlap < 0.24f)
            {
                float followThrough = 1f - Mathf.SmoothStep(0f, 1f, sinceSlap / 0.24f);
                pose.Apply(slapDirection * (0.17f * followThrough),
                    Vector2.one + new Vector2(-0.08f, 0.12f) * followThrough,
                    -slapDirection.x * 12f * followThrough);
                return;
            }

            if (wasTelegraphing)
            {
                float crouch = Mathf.SmoothStep(0f, 1f, (Time.time - slapStarted) / Mathf.Max(windup, Time.fixedDeltaTime));
                pose.Apply(Vector2.down * (0.06f * crouch), Vector2.one + new Vector2(0.13f, -0.19f) * crouch, 0f);
                return;
            }

            // Chuẩn hóa tốc độ về 0–1 để đổi nhịp bước.
            // Repeat giới hạn pha trong một vòng 2π trước khi tính độ nhún.
            float moving = Mathf.Clamp01(rb.linearVelocity.magnitude / Mathf.Max(data.moveSpeed, 0.01f));
            gait = Mathf.Repeat(gait + Time.deltaTime * Mathf.Lerp(4f, 12f, moving), 2f * Mathf.PI);
            float bob = Mathf.Sin(gait);
            pose.Apply(new Vector2(0f, Mathf.Abs(bob) * 0.055f * moving),
                Vector2.one + new Vector2(-0.02f, 0.03f) * bob,
                bob * 4f * moving);
        }

        // Nhờ spawner cấp một cục tóc ở vị trí mèo nếu đã gán loại quái cần sinh.
        void Shed()
        {
            if (SpawnRequest != null && hairballData != null)
                SpawnRequest(hairballData, rb.position);
        }

        // Nếu robot lướt hoặc còn miễn sát thương, bỏ qua cả phần đẩy lùi.
        void Slap()
        {
            if (player == null) return;
            var stats = player.GetComponent<PlayerStats>();
            if (stats == null || !stats.TryTakeContactDamage(slapDamage)) return;

            if (playerRb == null) playerRb = player.GetComponent<Rigidbody2D>();
            if (playerRb == null) return;

            Vector2 away = (playerRb.position - rb.position).normalized;
            float distance = slapKnockback;
            // Quét collider theo hướng đẩy.
            // Giới hạn quãng đường ở vật cản gần nhất rồi kiểm tra thêm biên phòng.
            if (playerRb.Cast(away, SlapWalls, slapObstructions, distance) > 0)
                distance = Mathf.Max(0f, slapObstructions[0].distance - Physics2D.defaultContactOffset);
            playerRb.position += away * distance;
            RoomBounds.Instance?.Constrain(playerRb);
        }

        // Ghi nhớ lần trước đã đổi màu để chỉ khôi phục một lần khi hết cảnh báo.
        void ApplyTelegraph(bool telegraphing)
        {
            if (telegraphing) { sr.color = telegraphColor; wasTelegraphing = true; }
            else if (wasTelegraphing) { sr.color = data.bodyColor; wasTelegraphing = false; }
        }

        // Chọn điểm trong hình tròn quanh robot. ClearPosition xét cả tường lẫn nội thất theo kích thước boss.
        void PickRoamTarget()
        {
            Vector2 around = player != null ? (Vector2)player.position : Vector2.zero;
            roamTarget = around + Random.insideUnitCircle * roamRadius;
            if (RoomBounds.Instance != null) roamTarget = RoomBounds.Instance.ClearPosition(roamTarget, RoomBounds.RadiusOf(gameObject));
        }

        // Xử lý sát thương theo lớp cha rồi gửi máu còn lại và máu tối đa để cập nhật HUD.
        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            GameEvents.RaiseBossHealth(health.Current, data.maxHealth);
        }

        // Hoàn tất xử lý chết ở lớp cha rồi báo GameManager quyết định qua phòng hoặc kết thúc.
        protected override void Die()
        {
            base.Die();  // Xử lý rơi bụi và tắt boss trước khi GameManager chuyển phòng.
            if (GameManager.Instance != null) GameManager.Instance.BossDefeated();
        }
    }
}
