using UnityEngine;

namespace VacuumSurvivor
{
    /// Boss Máy hút bụi cũ: the old handheld vacuum back for revenge. Cycles three attacks — Hút
    /// (pulls the robot in), Thổi (coughs out a ring of Bụi bông) and Lao (telegraphs, then dashes
    /// across the room). Timing lives in BossVacuumBrain; this applies it. Killing it wins the game.
    public class BossVacuum : EnemyBase
    {
        [SerializeField] EnemyData blowData;
        [SerializeField] float pullSpeed = 3f;
        [SerializeField] int blowCount = 8;
        [SerializeField] float dashSpeed = 12f;
        [SerializeField] Color telegraphColor = new Color(0.95f, 0.3f, 0.3f);

        public EnemyData BlowData { get => blowData; set => blowData = value; }
        public Color TelegraphColor { get => telegraphColor; set => telegraphColor = value; }

        BossVacuumBrain brain;
        Rigidbody2D playerRb;
        Vector2 dashDir;
        bool wasTelegraphing;
        BossPose pose;
        BossVacuumBrain.Phase visualPhase;
        float phaseStarted;
        float facing;

        protected override bool RecycleWhenFar => false;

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

        protected override void Move()
        {
            float dt = Time.fixedDeltaTime;
            var d = brain.Tick(dt);
            if (visualPhase != d.Phase)
            {
                visualPhase = d.Phase;
                if (d.Phase != BossVacuumBrain.Phase.RestAfterBlow)
                    phaseStarted = Time.fixedTime;
            }

            if (d.Pulling) Pull(dt);
            if (d.BlowBurst) Blow();
            ApplyTelegraph(d.DashTelegraphing);

            if (d.DashActive) rb.linearVelocity = dashDir * dashSpeed;
            else if (d.Pulling) rb.linearVelocity = Vector2.zero;   // standing still while it inhales
            else rb.linearVelocity = ApproachVelocity();
        }

        void LateUpdate()
        {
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

            if (direction.sqrMagnitude > 0.001f)
            {
                float aim = Vector2.SignedAngle(Vector2.down, direction);
                facing = Mathf.MoveTowardsAngle(facing, aim, 720f * Time.deltaTime);
            }
            Vector3 offset = Quaternion.Euler(0f, 0f, facing) * (Vector3.up * recoil);
            pose.Apply(offset, scale, facing);
        }

        void Pull(float dt)
        {
            if (player == null) return;
            if (playerRb == null) playerRb = player.GetComponent<Rigidbody2D>();
            if (playerRb == null) return;
            Vector2 toBoss = (rb.position - (Vector2)player.position).normalized;
            playerRb.position += toBoss * (pullSpeed * dt);
            if (RoomBounds.Instance != null) RoomBounds.Instance.Constrain(playerRb);
        }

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

        Vector2 ApproachVelocity()
        {
            if (player == null) return Vector2.zero;
            return ((Vector2)player.position - rb.position).normalized * data.moveSpeed;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            GameEvents.RaiseBossHealth(health.Current, data.maxHealth);
        }

        protected override void Die()
        {
            base.Die();
            if (GameManager.Instance != null) GameManager.Instance.BossDefeated();
        }
    }
}
