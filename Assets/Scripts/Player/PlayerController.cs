using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// <summary>
    /// Điều khiển robot bằng Rigidbody2D. Update nhận phím, FixedUpdate áp dụng vận tốc theo bước vật lý.
    /// SpeedMultiplier cho phép đế sạc làm chậm tạm thời mà vẫn giữ tốc độ đã nâng cấp.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        // moveSpeed là tốc độ đi thường khi chưa có hệ số từ đế sạc. Các thuộc tính Min giới hạn giá trị
        // nhỏ nhất nhập trong Inspector.
        // Tốc độ lướt 19 đơn vị/giây trong 0,16 giây đi được tối đa 3,04 đơn vị.
        [SerializeField] float moveSpeed = 5f;
        [SerializeField, Min(0.1f)] float dashSpeed = 19f;  // Tốc độ lướt, đơn vị thế giới mỗi giây.
        [SerializeField, Min(0.02f)] float dashDuration = 0.16f;  // Thời gian một lần lướt, tính bằng giây.
        [SerializeField, Min(0.1f)] float dashCooldown = 3f;  // Khoảng từ lúc bắt đầu lướt đến lần dùng tiếp.

        public float SpeedMultiplier { get; set; } = 1f;  // Hệ số tốc độ đi thường. Giá trị 1 giữ tốc độ gốc.
        // Hướng di chuyển cuối, dùng khi lướt từ trạng thái đứng yên.
        public Vector2 Facing { get; private set; } = Vector2.down;
        public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }  // Tốc độ nền được nâng cấp động cơ thay đổi.
        public float DashCooldownDuration => dashCooldown;  // Tổng số giây hồi dùng làm mẫu số trên HUD.
        // Số giây chờ, chặn về 0 nếu đã tới mốc dùng lại.
        public float DashCooldownRemaining => Mathf.Max(0f, dashReadyAt - Time.time);
        public bool IsDashing { get; private set; }  // PlayerStats dùng cờ này để tránh nhận đòn khi lướt.

        Rigidbody2D rb;  // Thân vật lý điều khiển robot.
        SpriteRenderer art;  // Ảnh robot làm mẫu cho dư ảnh lướt.
        Vector2 input;  // Vector điều hướng đọc từ bàn phím trong Update.
        Vector2 dashDirection;  // Hướng cố định của lần lướt đang chạy.
        float dashReadyAt;  // Thời điểm có thể lướt tiếp theo đồng hồ game.
        float dashTimeLeft;  // Thời lượng lướt còn lại, tính bằng giây.
        float nextEchoAt;  // Thời điểm sớm nhất tạo dư ảnh kế tiếp.
        ContactFilter2D dashObstacles;  // Bộ lọc chỉ xét lớp vật cản khi quét đường lướt.
        readonly RaycastHit2D[] dashHit = new RaycastHit2D[1];  // Dùng lại mảng một phần tử vì chỉ cần vật chắn đầu tiên.
        float rootedUntil = -999f;  // Mốc âm nằm trong quá khứ để robot được di chuyển ngay từ đầu.

        /// <summary>Dây sạc giữ chân đến mốc rootedUntil. Lướt đúng lúc sẽ tránh được hiệu ứng này.</summary>
        public void Root(float seconds)
        {
            if (!IsDashing) rootedUntil = Time.time + seconds;
        }

        /// <summary>
        /// Mỗi lần nâng tăng 0,02 giây lướt. Giảm cả thời gian hồi cơ bản và thời gian đang chờ.
        /// </summary>
        public void UpgradeDash(float seconds)
        {
            dashDuration += 0.02f;
            dashCooldown = Mathf.Max(0.1f, dashCooldown - seconds);
            dashReadyAt -= seconds;
        }

        // Giữ tham chiếu vật lý, ảnh và lớp Default của vật cản.
        // Đăng ký Transform để GameManager tìm robot nhanh.
        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            art = GetComponentInChildren<SpriteRenderer>();
            dashObstacles.SetLayerMask(LayerMask.GetMask("Default"));
            if (GameManager.Instance != null) GameManager.Instance.Player = transform;
        }

        // Khi đổi phòng, xóa phần lướt còn lại để robot không tự lao đi sau thông báo.
        void OnEnable() => GameEvents.LevelChanged += CancelDash;
        // Hủy đăng ký trước khi dừng phần lướt còn lại để khi bật lại không tiếp tục cú lướt cũ.
        void OnDisable()
        {
            GameEvents.LevelChanged -= CancelDash;
            CancelDash(0, null);
        }

        // index và room theo chữ ký LevelChanged.
        // Phòng nào cũng phải xóa thời lượng còn lại và cờ miễn sát thương.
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

        /// <summary>
        /// Phím Space và nút trên HUD gọi chung hàm này. Khóa hướng ngay lúc lướt và bắt đầu tính hồi chiêu.
        /// </summary>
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

        // Bước vật lý chọn lướt hoặc đi thường, cuối cùng đều giới hạn vào phòng.
        // Vận tốc là quãng đường chia cho số giây của bước.
        void FixedUpdate()
        {
            IsDashing = dashTimeLeft > 0f;
            if (IsDashing)
            {
                // skin là khoảng hở với tường.
                // Bước cuối có thể ngắn hơn một nhịp vật lý nên chỉ dùng thời gian còn lại.
                const float skin = 0.02f;
                float step = Time.fixedDeltaTime;
                float distance = dashSpeed * Mathf.Min(step, dashTimeLeft);
                dashTimeLeft = Mathf.Max(0f, dashTimeLeft - step);
                // Quét hình collider dọc đường lướt,
                // dừng ngay trước vật cản để tránh xuyên tường ở tốc độ cao.
                if (rb.Cast(dashDirection, dashObstacles, dashHit, distance + skin) > 0)
                {
                    distance = Mathf.Max(0f, dashHit[0].distance - skin);
                    dashTimeLeft = 0f;
                }
                // Chia quãng đường an toàn cho cả bước vật lý để tính lại vận tốc.
                // Ví dụ chỉ còn 0,1 đơn vị trước tường,
                // bước 0,02 giây thì tốc độ tối đa ở bước này là 5 đơn vị/giây.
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

        // WASD và các phím mũi tên cùng điều khiển hai trục.
        // Hai phím ngược chiều trên một trục triệt tiêu nhau.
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
