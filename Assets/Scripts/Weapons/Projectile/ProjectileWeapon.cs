using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Fires at the nearest visible trash on a cooldown; extra shots fan out around the aim.
    public class ProjectileWeapon : WeaponBase
    {
        [SerializeField] GameObjectPool pool;
        [SerializeField] float[] damage = { 12f, 14f, 16f, 16f, 18f };
        [SerializeField] float[] cooldown = { 1.2f, 1.05f, 0.9f, 0.8f, 0.7f };
        [SerializeField] int[] shots = { 1, 1, 2, 2, 3 };
        [SerializeField] float[] range = { 6f, 6.5f, 7f, 7.5f, 8f };
        [SerializeField] float speed = 13f;
        [SerializeField] float spread = 30f;   // total fan angle across a multi-shot volley

        public GameObjectPool Pool { get => pool; set => pool = value; }
        public override WeaponKind Kind => WeaponKind.Projectile;
        public float CooldownDuration => ProjectileStats.For(damage, cooldown, shots, range, speed, Level).Cooldown;
        public float CooldownRemaining => Mathf.Max(0f, cooldownLeft);

        ContactFilter2D enemies;
        float cooldownLeft;
        bool mirrorVolley;
        readonly List<Collider2D> candidates = new List<Collider2D>(32);

        void Awake()
        {
            enemies.SetLayerMask(LayerMask.GetMask("Enemy"));
            enemies.useTriggers = true;
        }

        void Update()
        {
            bool playing = GameManager.Instance == null || GameManager.Instance.Current == GameManager.State.Playing;
            if (!Owned || !playing || pool == null || Time.timeScale == 0f) return;

            cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.deltaTime);
            if (cooldownLeft > 0f) return;

            ProjectileTuning t = ProjectileStats.For(damage, cooldown, shots, range, speed, Level);
            if (!TryAim(t, out var aim)) return;
            Fire(aim, t);
            cooldownLeft = t.Cooldown;
            GameEvents.RaiseShot();
        }

        bool TryAim(ProjectileTuning tuning, out Vector2 aim)
        {
            Vector2 origin = transform.position;
            Physics2D.OverlapCircle(origin, tuning.Range, enemies, candidates);
            float best = float.PositiveInfinity;
            aim = Vector2.zero;
            foreach (var candidate in candidates)
            {
                if (!candidate.TryGetComponent<IDamageable>(out _)) continue;
                Vector2 target = candidate.bounds.center;
                Vector2 offset = target - origin;
                float distance = offset.sqrMagnitude;
                if (distance <= 0.0001f || distance >= best || Projectile.IsObstructed(origin, target)) continue;
                best = distance;
                var body = candidate.attachedRigidbody;
                Vector2 lead = body != null ? Targeting.Lead(offset, body.linearVelocity, tuning.Speed) : offset;
                aim = lead.sqrMagnitude > 0.0001f && lead.sqrMagnitude <= tuning.Range * tuning.Range &&
                      !Projectile.IsObstructed(origin, origin + lead) ? lead.normalized : offset.normalized;
            }
            return best < float.PositiveInfinity;
        }

        void Fire(Vector2 aim, ProjectileTuning t)
        {
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float step = spread / Mathf.Max(2, t.Shots - 1);
            mirrorVolley = !mirrorVolley;
            Vector2 origin = transform.position;
            Vector2 muzzle = origin + aim * 0.3f;
            if (!Projectile.IsObstructed(origin, muzzle))
                WorldFeedback.Hit(muzzle, aim, new Color(0.4f, 0.9f, 1f), 0.5f + 0.12f * t.Shots);
            for (int i = 0; i < t.Shots; i++)
            {
                int side = (i % 2 == 0) == mirrorVolley ? -1 : 1;
                float a = (baseAngle + (i + 1) / 2 * step * side) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var go = pool.Get(transform.position);
                var p = go.GetComponent<Projectile>();
                if (p != null) p.Launch(dir, t.Speed, t.Damage, pool, t.Range);
            }
        }
    }
}
