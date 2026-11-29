using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Sweeps each flight step against trash and room geometry, then returns to its pool.
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float lifetime = 2f;

        static readonly RaycastHit2D[] wallHits = new RaycastHit2D[1];
        static readonly ContactFilter2D walls = new ContactFilter2D { useLayerMask = true, layerMask = 1 };

        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(8);
        ContactFilter2D targets;
        Rigidbody2D body;
        CircleCollider2D shape;
        Vector2 velocity;
        float damage;
        float travelLeft;
        GameObjectPool pool;
        TrailRenderer streak;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<CircleCollider2D>();
            targets.SetLayerMask(LayerMask.GetMask("Default", "Enemy"));
            targets.useTriggers = true;
            streak = GetComponent<TrailRenderer>();
        }

        public void Launch(Vector2 direction, float speed, float dmg, GameObjectPool owner, float range = float.PositiveInfinity)
        {
            body.position = transform.position;
            body.linearVelocity = Vector2.zero;
            velocity = direction.normalized * speed;
            damage = dmg;
            pool = owner;
            travelLeft = Mathf.Min(range, speed * lifetime);
            body.rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (streak != null) streak.Clear();
        }

        void FixedUpdate()
        {
            if (travelLeft <= 0f)
            {
                Recycle();
                return;
            }

            float distance = Mathf.Min(travelLeft, velocity.magnitude * Time.fixedDeltaTime);
            Vector2 direction = velocity.normalized;
            Physics2D.CircleCast(body.position, RoomBounds.RadiusOf(gameObject), direction, targets, hits, distance);
            foreach (var hit in hits)
            {
                if (hit.collider == shape) continue;
                bool wall = hit.collider.gameObject.layer == 0 && !hit.collider.isTrigger;
                var target = hit.collider.GetComponent<IDamageable>();
                if (!wall && target == null) continue;
                target?.TakeDamage(damage);
                WorldFeedback.Splash(hit.point, wall ? 0.65f : 0.85f);
                Recycle();
                return;
            }

            travelLeft -= distance;
            body.MovePosition(body.position + direction * distance);
        }

        internal static bool IsObstructed(Vector2 from, Vector2 to) =>
            Physics2D.Linecast(from, to, walls, wallHits) > 0;

        void Recycle()
        {
            if (pool != null) pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
