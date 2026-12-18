using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// Điều khiển robot bằng Rigidbody2D. Update nhận phím, FixedUpdate áp dụng vận tốc theo bước vật lý.
    /// SpeedMultiplier cho phép đế sạc làm chậm tạm thời mà vẫn giữ tốc độ đã nâng cấp.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        // Tốc độ tính theo đơn vị thế giới mỗi giây. Với mặc định, một lần lướt đi tối đa 19 × 0,16 = 3,04 đơn vị.
        [SerializeField] float moveSpeed = 5f;
        [SerializeField, Min(0.1f)] float dashSpeed = 19f;
        [SerializeField, Min(0.02f)] float dashDuration = 0.16f;
        [SerializeField, Min(0.1f)] float dashCooldown = 3f;

        public float SpeedMultiplier { get; set; } = 1f;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
        public float DashCooldownDuration => dashCooldown;
        public float DashCooldownRemaining => Mathf.Max(0f, dashReadyAt - Time.time);
        public bool IsDashing { get; private set; }

        Rigidbody2D rb;
        SpriteRenderer art;
        Vector2 input;
        Vector2 dashDirection;
        float dashReadyAt;
        float dashTimeLeft;
        float nextEchoAt;
        ContactFilter2D dashObstacles;
        readonly RaycastHit2D[] dashHit = new RaycastHit2D[1];
        float rootedUntil = -999f;  // Mốc âm nằm trong quá khứ để robot được di chuyển ngay từ đầu.

        /// Dây sạc giữ chân đến mốc rootedUntil. Lướt đúng lúc sẽ tránh được hiệu ứng này.
        public void Root(float seconds)
        {
            if (!IsDashing) rootedUntil = Time.time + seconds;
        }

        /// Mỗi lần nâng tăng 0,02 giây lướt. Giảm cả thời gian hồi cơ bản và thời gian đang chờ.
        public void UpgradeDash(float seconds)
        {
            dashDuration += 0.02f;
            dashCooldown = Mathf.Max(0.1f, dashCooldown - seconds);
            dashReadyAt -= seconds;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            art = GetComponentInChildren<SpriteRenderer>();
            dashObstacles.SetLayerMask(LayerMask.GetMask("Default"));
            if (GameManager.Instance != null) GameManager.Instance.Player = transform;
        }

        // Khi đổi phòng, xóa phần lướt còn lại để robot không tự lao đi sau thông báo.
        void OnEnable() => GameEvents.LevelChanged += CancelDash;
        void OnDisable()
        {
            GameEvents.LevelChanged -= CancelDash;
            CancelDash(0, null);
        }

        void CancelDash(int index, string room)
        {
            dashTimeLeft = 0f;
            IsDashing = false;
        }

        // Ghi nhớ hướng di chuyển gần nhất, kể cả khi đã thả phím rồi mới nhấn Space.
        void Update()
        {
            if (!GameManager.AcceptsPlayerInput) return;

            input = ReadMove();
            if (input.sqrMagnitude > 0.01f) Facing = input.normalized;
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) TryDash();
        }

        /// Phím Space và nút trên HUD gọi chung hàm này. Khóa hướng ngay lúc lướt và bắt đầu tính hồi chiêu.
        public bool TryDash()
        {
            if (!GameManager.AcceptsPlayerInput) return false;
            if (DashCooldownRemaining > 0f || dashTimeLeft > 0f || Time.time < rootedUntil)
                return false;

            dashDirection = Facing;
            dashTimeLeft = dashDuration;
            dashReadyAt = Time.time + dashCooldown;  // Lưu thời điểm dùng lại được, tính từ lúc bắt đầu lướt.
            nextEchoAt = 0f;
            WorldFeedback.Hit(transform.position, -dashDirection, new Color(0.59f, 0.98f, 0.83f), 1f);
            return true;
        }

        void FixedUpdate()
        {
            IsDashing = dashTimeLeft > 0f;
            if (IsDashing)
            {
                // skin là khoảng hở với tường. Bước cuối có thể ngắn hơn một nhịp vật lý nên chỉ dùng thời gian còn lại.
                const float skin = 0.02f;
                float step = Time.fixedDeltaTime;
                float distance = dashSpeed * Mathf.Min(step, dashTimeLeft);
                dashTimeLeft = Mathf.Max(0f, dashTimeLeft - step);
                // Quét hình collider dọc đường lướt, dừng ngay trước vật cản để tránh xuyên tường ở tốc độ cao.
                if (rb.Cast(dashDirection, dashObstacles, dashHit, distance + skin) > 0)
                {
                    distance = Mathf.Max(0f, dashHit[0].distance - skin);
                    dashTimeLeft = 0f;
                }
                rb.linearVelocity = dashDirection * (distance / step);
                if (distance > 0f && Time.time >= nextEchoAt)
                {
                    WorldFeedback.DashEcho(art);
                    nextEchoAt = Time.time + 0.04f;  // Hai dư ảnh liên tiếp cách nhau ít nhất 0,04 giây.
                }
            }
            else
            {
                // Chuẩn hóa vector để đi chéo (1, 1) có cùng tốc độ với đi ngang (1, 0).
                rb.linearVelocity = Time.time < rootedUntil ? Vector2.zero : input.normalized * (moveSpeed * SpeedMultiplier);
            }
            // Kiểm tra cả vị trí lẫn vận tốc, áp dụng cho đi thường và lướt.
            if (RoomBounds.Instance != null) RoomBounds.Instance.Constrain(rb);
        }

        static Vector2 ReadMove()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                    - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                    - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }
    }
}
