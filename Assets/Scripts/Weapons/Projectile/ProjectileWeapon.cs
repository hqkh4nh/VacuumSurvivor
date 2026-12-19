using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Vòi xịt nước tự tìm quái gần có đường bắn thông thoáng.
    /// Projectile xử lý va chạm sau khi viên nước rời nòng.
    /// </summary>
    public class ProjectileWeapon : WeaponBase
    {
        [SerializeField] GameObjectPool pool;  // Nơi lấy đạn đã tạo sẵn và nhận lại khi bay xong.
        [SerializeField] float[] damage = { 12f, 14f, 16f, 16f, 18f };  // Sát thương từng viên ở mỗi cấp.
        // Thời gian chờ giữa hai lần bắn, tính bằng giây.
        [SerializeField] float[] cooldown = { 1.2f, 1.05f, 0.9f, 0.8f, 0.7f };
        [SerializeField] int[] shots = { 1, 1, 2, 2, 3 };  // Số viên mỗi loạt. Mặc định từ cấp 3 bắt đầu bắn hai viên.
        [SerializeField] float[] range = { 6f, 6.5f, 7f, 7.5f, 8f };  // Khoảng cách tối đa để ngắm và bắn.
        [SerializeField] float speed = 13f;  // Tốc độ đạn dùng chung cho mọi cấp.
        [SerializeField] float spread = 30f;  // Góc xòe dùng để tính độ lệch giữa các viên trong cùng loạt.

        public GameObjectPool Pool { get => pool; set => pool = value; }  // VSBuild gán kho đạn cho vòi khi dựng robot.
        public override WeaponKind Kind => WeaponKind.Projectile;  // Mã liên kết thẻ vòi xịt và ô trang bị.
        // HUD đọc thời gian hồi của đúng cấp hiện tại.
        public float CooldownDuration => ProjectileStats.For(damage, cooldown, shots, range, speed, Level).Cooldown;
        public float CooldownRemaining => Mathf.Max(0f, cooldownLeft);  // Thời gian còn lại hiển thị trên ô AUTO.

        ContactFilter2D enemies;  // Xét các collider địch, kể cả loại dùng trigger.
        float cooldownLeft;  // Bộ đếm giây tới lần được phép bắn.
        bool mirrorVolley;  // Đảo bên viên phụ giữa hai loạt để tránh lệch một phía.
        // Danh sách dùng lại cho mỗi lần tìm địch. 32 là sức chứa ban đầu.
        readonly List<Collider2D> candidates = new List<Collider2D>(32);

        // Thiết lập bộ lọc một lần để các truy vấn sau chỉ xét đối tượng trên layer Enemy.
        void Awake()
        {
            enemies.SetLayerMask(LayerMask.GetMask("Enemy"));
            enemies.useTriggers = true;
        }

        // Chỉ bắn khi có vũ khí, có đạn từ pool và game đang chạy. Đếm hồi xong mới thử tìm mục tiêu.
        void Update()
        {
            if (!CanFire || pool == null || Time.timeScale == 0f) return;

            cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.deltaTime);
            if (cooldownLeft > 0f) return;

            ProjectileTuning t = ProjectileStats.For(damage, cooldown, shots, range, speed, Level);
            // Chỉ bắt đầu hồi chiêu và phát âm thanh khi tìm được hướng bắn.
            if (!TryAim(t, out var aim)) return;
            Fire(aim, t);
            cooldownLeft = t.Cooldown;
            GameEvents.RaiseShot();
        }

        // So sánh khoảng cách bình phương giữa các mục tiêu có
        // thể nhận sát thương, bỏ qua mục tiêu bị tường chắn.
        bool TryAim(ProjectileTuning tuning, out Vector2 aim)
        {
            Vector2 origin = transform.position;
            Physics2D.OverlapCircle(origin, tuning.Range, enemies, candidates);
            // best giữ bình phương khoảng cách nhỏ nhất đã thấy.
            // Mốc vô cực cho phép ứng viên hợp lệ đầu tiên được chọn ngay.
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
                // Thử đón đầu theo vận tốc của quái.
                // Nếu điểm dự đoán ngoài tầm hoặc bị chắn thì ngắm vị trí hiện tại.
                Vector2 lead = body != null ? Targeting.Lead(offset, body.linearVelocity, tuning.Speed) : offset;
                aim = lead.sqrMagnitude > 0.0001f && lead.sqrMagnitude <= tuning.Range * tuning.Range &&
                      !Projectile.IsObstructed(origin, origin + lead) ? lead.normalized : offset.normalized;
            }
            return best < float.PositiveInfinity;
        }

        // aim là hướng đã ngắm. Atan2 đổi hướng sang góc, step chia khoảng giữa các viên khi bắn nhiều tia.
        void Fire(Vector2 aim, ProjectileTuning t)
        {
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            float step = spread / Mathf.Max(2, t.Shots - 1);
            mirrorVolley = !mirrorVolley;
            Vector2 origin = transform.position;
            // Điểm lóe nước cách tâm 0,3 đơn vị dọc hướng ngắm.
            // Chỉ vẽ khi đoạn tới đầu vòi không bị tường che.
            Vector2 muzzle = origin + aim * 0.3f;
            if (!Projectile.IsObstructed(origin, muzzle))
                WorldFeedback.Hit(muzzle, aim, new Color(0.4f, 0.9f, 1f), 0.5f + 0.12f * t.Shots);
            // Phép chia nguyên cho 2 tạo dãy 0, 1, 1, 2, 2.
            // Viên đầu đi thẳng, các viên tiếp lệch luân phiên hai bên.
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
