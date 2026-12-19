using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>Boss máy hút bụi kéo robot lại gần, thổi ra một vòng quái rồi báo hướng và lao thẳng.</summary>
    public class BossVacuum : EnemyBase
    {
        [SerializeField] EnemyData blowData;  // Loại quái được thổi ra xung quanh thân boss.
        // Tốc độ hút và lao tính bằng đơn vị mỗi giây.
        // Với 8 quái mỗi lần thổi, hai vị trí kề nhau lệch 360/8 = 45 độ.
        [SerializeField] float pullSpeed = 3f;
        [SerializeField] int blowCount = 8;  // Số vị trí chia đều trên đường tròn khi thổi.
        [SerializeField] float dashSpeed = 12f;  // Tốc độ lao thẳng theo đơn vị mỗi giây.
        [SerializeField] Color telegraphColor = new Color(0.95f, 0.3f, 0.3f);  // Màu báo trước khi chuyển sang pha lao.

        // Các thuộc tính để VSBuild gán loại quái được thổi ra và màu báo hướng trên prefab.
        public EnemyData BlowData { get => blowData; set => blowData = value; }
        public Color TelegraphColor { get => telegraphColor; set => telegraphColor = value; }

        BossVacuumBrain brain;  // Quản lý trình tự và thời lượng từng pha.
        Rigidbody2D playerRb;  // Thân vật lý được kéo về phía boss.
        Vector2 dashDir;  // Hướng khóa từ đầu pha cảnh báo.
        bool wasTelegraphing;  // Phân biệt vừa vào pha báo với việc đang tiếp tục báo.
        BossPose pose;  // Tạo tư thế cho ảnh con mà giữ nguyên thân vật lý.
        BossVacuumBrain.Phase visualPhase;  // Pha dùng để chọn tư thế ở LateUpdate.
        float phaseStarted;  // Thời điểm bắt đầu chuyển động hình ảnh hiện tại.
        float facing;  // Góc hiển thị theo độ, lấy hướng xuống làm mốc.

        // Giữ boss ở vị trí do hành vi điều khiển kể cả khi không có RoomBounds.
        protected override bool RecycleWhenFar => false;

        // Đặt lại trạng thái hành vi, hướng, màu và bộ đếm trước khi báo máu ban đầu cho HUD.
        protected override void OnEnable()
        {
            base.OnEnable();
            brain = new BossVacuumBrain();
            wasTelegraphing = false;
            dashDir = Vector2.zero;
            visualPhase = brain.Current;
            phaseStarted = Time.time;
            facing = 0f;
            pose ??= new BossPose(sr);
            pose.Apply(Vector2.zero, Vector2.one, facing);
            GameEvents.RaiseBossSpawned(data.maxHealth);
            GameEvents.RaiseBossHealth(health.Current, data.maxHealth);
        }

        // Tách quyết định theo thời gian từ BossVacuumBrain khỏi thao tác trên Rigidbody2D và các quái con.
        protected override void Move()
        {
            float dt = Time.fixedDeltaTime;
            var d = brain.Tick(dt);
            if (visualPhase != d.Phase)
            {
                visualPhase = d.Phase;
                // Pha thổi chỉ kéo dài một bước.
                // Dùng chung mốc với thời gian nghỉ ngay sau đó để hình giật lùi đủ lâu.
                if (d.Phase != BossVacuumBrain.Phase.RestAfterBlow)
                    phaseStarted = Time.fixedTime;
            }

            if (d.Pulling) Pull(dt);
            if (d.BlowBurst) Blow();
            ApplyTelegraph(d.DashTelegraphing);

            if (d.DashActive) rb.linearVelocity = dashDir * dashSpeed;
            else if (d.Pulling) rb.linearVelocity = Vector2.zero;  // Boss đứng yên trong lúc hút.
            else rb.linearVelocity = ApproachVelocity();
        }

        // Dựa vào thời gian từ đầu pha để nghiêng và co giãn hình qua BossPose, độc lập với va chạm.
        void LateUpdate()
        {
            // elapsed tính từ đầu hiệu ứng. direction cho góc xoay,
            // scale cho độ nén và recoil cho quãng lùi của ảnh con.
            float elapsed = Time.time - phaseStarted;
            Vector2 direction = rb.linearVelocity;
            Vector2 scale = Vector2.one;
            float recoil = 0f;

            switch (visualPhase)
            {
                case BossVacuumBrain.Phase.Suck:
                    if (player != null) direction = (Vector2)player.position - rb.position;
                    float intake = Mathf.Sin(elapsed * 19f) * 0.035f;
                    scale += new Vector2(0.07f, -0.04f) + new Vector2(intake, -intake);
                    break;
                case BossVacuumBrain.Phase.RestAfterSuck:
                    float pressure = Mathf.SmoothStep(0f, 1f, elapsed / BossVacuumBrain.DefaultRestDuration);
                    scale += new Vector2(0.10f, 0.10f) * pressure;
                    break;
                case BossVacuumBrain.Phase.Blow:
                case BossVacuumBrain.Phase.RestAfterBlow:
                    float burst = 1f - Mathf.SmoothStep(0f, 1f, elapsed / 0.25f);
                    scale += new Vector2(0.16f, -0.09f) * burst;
                    recoil = 0.09f * burst;
                    break;
                case BossVacuumBrain.Phase.DashTelegraph:
                    direction = dashDir;
                    float charge = Mathf.SmoothStep(0f, 1f, elapsed / BossVacuumBrain.DefaultTelegraphDuration);
                    scale += new Vector2(0.10f, -0.16f) * charge;
                    recoil = charge * 0.13f;
                    break;
                case BossVacuumBrain.Phase.Dash:
                    direction = dashDir;
                    scale = new Vector2(0.92f, 1.12f);
                    break;
                case BossVacuumBrain.Phase.RestAfterDash:
                    float braking = 1f - Mathf.SmoothStep(0f, 1f, elapsed / 0.25f);
                    scale += new Vector2(0.10f, -0.15f) * braking;
                    break;
            }

            // Giữ góc cũ khi hướng gần bằng 0.
            // Giới hạn góc quay ở 720 độ mỗi giây để ảnh không giật khi đổi đích.
            if (direction.sqrMagnitude > 0.001f)
            {
                float aim = Vector2.SignedAngle(Vector2.down, direction);
                facing = Mathf.MoveTowardsAngle(facing, aim, 720f * Time.deltaTime);
            }
            Vector3 offset = Quaternion.Euler(0f, 0f, facing) * (Vector3.up * recoil);
            pose.Apply(offset, scale, facing);
        }

        // Dịch robot về phía boss một đoạn bằng tốc độ hút nhân thời gian của bước vật lý.
        void Pull(float dt)
        {
            if (player == null) return;
            if (playerRb == null) playerRb = player.GetComponent<Rigidbody2D>();
            if (playerRb == null) return;
            Vector2 toBoss = (rb.position - (Vector2)player.position).normalized;
            playerRb.position += toBoss * (pullSpeed * dt);
            if (RoomBounds.Instance != null) RoomBounds.Instance.Constrain(playerRb);
        }

        // Chia đều góc quanh boss rồi dùng cos và sin để đặt quái trên đường tròn bán kính 1,2.
        void Blow()
        {
            if (SpawnRequest == null || blowData == null) return;
            for (int i = 0; i < blowCount; i++)
            {
                float a = i * (Mathf.PI * 2f / blowCount);
                Vector2 pos = rb.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.2f;
                SpawnRequest(blowData, pos);
            }
        }

        // Ghi lại hướng lúc bắt đầu báo đòn để robot có thể né trước khi boss lao theo hướng đó.
        void ApplyTelegraph(bool telegraphing)
        {
            if (telegraphing)
            {
                if (!wasTelegraphing && player != null)
                    dashDir = ((Vector2)player.position - rb.position).normalized;
                sr.color = telegraphColor;
                wasTelegraphing = true;
            }
            else if (wasTelegraphing)
            {
                sr.color = data.bodyColor;
                wasTelegraphing = false;
            }
        }

        // Trả vận tốc đuổi cơ bản hướng về robot. Mất mục tiêu thì đứng yên.
        Vector2 ApproachVelocity()
        {
            if (player == null) return Vector2.zero;
            return ((Vector2)player.position - rb.position).normalized * data.moveSpeed;
        }

        // Sau khi trừ máu qua EnemyBase, phát cả máu hiện tại và tối đa cho thanh boss.
        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            GameEvents.RaiseBossHealth(health.Current, data.maxHealth);
        }

        // GameManager quyết định thắng hay qua phòng dựa trên tiến độ Campaign.
        protected override void Die()
        {
            base.Die();
            if (GameManager.Instance != null) GameManager.Instance.BossDefeated();
        }
    }
}
