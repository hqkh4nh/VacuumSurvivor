using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// Reads WASD/arrow input and drives the robot with Rigidbody2D velocity.
    /// SpeedMultiplier lets other systems (the charging dock) slow the robot without
    /// touching its base speed.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 5f;
        [SerializeField, Min(0.1f)] float dashSpeed = 19f;
        [SerializeField, Min(0.02f)] float dashDuration = 0.16f;
        [SerializeField, Min(0.1f)] float dashCooldown = 3f;

        public float SpeedMultiplier { get; set; } = 1f;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public float MoveSpeed { get => moveSpeed; set => moveSpeed = value; }
        public float DashCooldownDuration => dashCooldown;
        public float DashCooldownRemaining => Mathf.Max(0f, dashReadyAt - Time.time);
        public float DashCooldown => dashCooldown;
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
        float rootedUntil = -999f;

        /// Pins the robot in place briefly (Dây sạc wraps the wheels).
        public void Root(float seconds)
        {
            if (!IsDashing) rootedUntil = Time.time + seconds;
        }

        /// Extends the next dash and reduces its recharge.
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

        void Update()
        {
            if (Time.timeScale == 0f ||
                (GameManager.Instance != null && GameManager.Instance.Current != GameManager.State.Playing)) return;

            input = ReadMove();
            if (input.sqrMagnitude > 0.01f) Facing = input.normalized;
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) TryDash();
        }

        /// Triggers a dash in the current facing direction if ready and not rooted.
        public bool TryDash()
        {
            if (Time.timeScale == 0f ||
                (GameManager.Instance != null && GameManager.Instance.Current != GameManager.State.Playing))
                return false;
            if (DashCooldownRemaining > 0f || dashTimeLeft > 0f || Time.time < rootedUntil)
                return false;

            dashDirection = Facing;
            dashTimeLeft = dashDuration;
            dashReadyAt = Time.time + dashCooldown;
            nextEchoAt = 0f;
            WorldFeedback.Hit(transform.position, -dashDirection, new Color(0.59f, 0.98f, 0.83f), 1f);
            return true;
        }

        void FixedUpdate()
        {
            IsDashing = dashTimeLeft > 0f;
            if (IsDashing)
            {
                const float skin = 0.02f;
                float step = Time.fixedDeltaTime;
                float distance = dashSpeed * Mathf.Min(step, dashTimeLeft);
                dashTimeLeft = Mathf.Max(0f, dashTimeLeft - step);
                if (rb.Cast(dashDirection, dashObstacles, dashHit, distance + skin) > 0)
                {
                    distance = Mathf.Max(0f, dashHit[0].distance - skin);
                    dashTimeLeft = 0f;
                }
                rb.linearVelocity = dashDirection * (distance / step);
                if (distance > 0f && Time.time >= nextEchoAt)
                {
                    WorldFeedback.DashEcho(art);
                    nextEchoAt = Time.time + 0.04f;
                }
            }
            else
            {
                rb.linearVelocity = Time.time < rootedUntil ? Vector2.zero : input.normalized * (moveSpeed * SpeedMultiplier);
            }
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
