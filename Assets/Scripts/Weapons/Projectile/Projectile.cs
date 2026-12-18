using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Viên nước quét toàn bộ đoạn bay mỗi bước vật lý để không xuyên qua vật mỏng khi bay nhanh.
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float lifetime = 2f;

        static readonly RaycastHit2D[] wallHits = new RaycastHit2D[1];
        // Mặt nạ 1 bật bit số 0, tương ứng lớp Default dùng cho vật cản.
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

        // Đặt lại trạng thái khi lấy từ pool. Xóa vệt cũ để không nối điểm trúng lần trước với nòng súng.
        public void Launch(Vector2 direction, float speed, float dmg, GameObjectPool owner, float range = float.PositiveInfinity)
        {
            body.position = transform.position;
            body.linearVelocity = Vector2.zero;
            velocity = direction.normalized * speed;
            damage = dmg;
            pool = owner;
            // Quãng bay tối đa bị giới hạn bởi cả tầm vũ khí lẫn vận tốc nhân thời gian tồn tại.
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
            // Quét hình tròn theo kích thước viên nước. Gặp tường đặc hoặc mục tiêu hợp lệ đầu tiên thì dừng và thu hồi.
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

        // ProjectileWeapon kiểm tra đường ngắm trước khi bắn. Khi đạn đã bay, CircleCast mới xét va chạm thực tế.
        internal static bool IsObstructed(Vector2 from, Vector2 to) =>
            Physics2D.Linecast(from, to, walls, wallHits) > 0;

        void Recycle()
        {
            if (pool != null) pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
