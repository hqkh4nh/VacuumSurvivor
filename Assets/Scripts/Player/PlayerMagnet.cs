using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// <summary>Hút bụi để lên cấp. SuctionWeapon xử lý sát thương lên địch riêng.</summary>
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerMagnet : MonoBehaviour
    {
        [SerializeField] float baseRadius = 1.5f;  // Tầm kéo bụi cơ bản quanh tâm robot.
        [SerializeField] float collectDistance = 0.35f;  // Khoảng cách đủ gần để ghi nhận đã nhặt.
        [SerializeField, Min(0.1f)] float boostDuration = 2.5f;  // Số giây E còn tác dụng sau khi bấm.
        [SerializeField, Min(0.1f)] float boostCooldown = 12f;  // Số giây chờ từ lần kích hoạt trước.
        [SerializeField, Min(0f)] float bonusRadius = 3.5f;  // Phần bán kính cộng thêm khi bật E.

        public float RadiusMultiplier { get; set; } = 1f;  // Hệ số nhân tầm cơ bản trước khi cộng thưởng của E.
        // Với hệ số 1, phím E tăng bán kính mặc định từ 1,5 lên 5 trong 2,5 giây.
        public float Radius => baseRadius * RadiusMultiplier + (BoostRemaining > 0f ? bonusRadius : 0f);
        public float BoostDuration => boostDuration;  // Tổng thời gian có hiệu lực để HUD tính tỉ lệ.
        public float BoostCooldownDuration => boostCooldown;  // Tổng thời gian hồi sau các nâng cấp.
        public float BoostRemaining => Mathf.Max(0f, boostUntil - Time.time);  // Số giây còn được cộng tầm hút.
        public float BoostCooldownRemaining => Mathf.Max(0f, boostReadyAt - Time.time);  // Số giây tới lần bấm E tiếp theo.

        int pickupMask;  // Lọc collider của lớp Pickup khi quét vùng tròn.
        PlayerStats stats;  // Nơi ghi nhận bụi và xử lý lên cấp.
        SuctionFlowEffect boostFlow;  // Hiệu ứng dòng hút chỉ bật trong thời gian tăng cường.
        float boostUntil;  // Mốc kết thúc tăng cường theo Time.time.
        float boostReadyAt;  // Mốc kỹ năng hết hồi, được tính ngay lúc bấm.

        /// <summary>
        /// Tăng phạm vi khi bật E và giảm hồi chiêu một giây,
        /// giữ thời gian hồi ít nhất bằng thời lượng hiệu ứng.
        /// </summary>
        public void UpgradeBoost(float radius)
        {
            bonusRadius += radius;
            boostCooldown = Mathf.Max(boostDuration, boostCooldown - 1f);
            boostReadyAt -= 1f;
        }

        /// <summary>
        /// Tính cả hai mốc từ thời điểm kích hoạt. Hồi chiêu đã chạy trong lúc kỹ năng có hiệu lực.
        /// </summary>
        public bool TryTriggerBoost()
        {
            if (!GameManager.AcceptsPlayerInput) return false;
            if (BoostCooldownRemaining > 0f || BoostRemaining > 0f) return false;

            boostUntil = Time.time + boostDuration;
            boostReadyAt = Time.time + boostCooldown;
            WorldFeedback.Pickup(transform.position, new Color(0.45f, 0.82f, 0.98f));
            return true;
        }

        // Lưu bộ lọc và PlayerStats để không tìm lại mỗi khung.
        void Awake()
        {
            pickupMask = LayerMask.GetMask("Pickup");
            stats = GetComponent<PlayerStats>();
        }

        // Nhận E nếu game cho điều khiển, sau đó cập nhật cả sức hút thụ động và hiệu ứng tăng cường.
        void Update()
        {
            if (!GameManager.AcceptsPlayerInput) return;

            if (Keyboard.current?.eKey.wasPressedThisFrame == true) TryTriggerBoost();

            AnimateBoost();
            // Lọc lớp Pickup trước rồi chỉ kéo đối tượng có Dust, tránh kéo nhầm đế sạc và vật phẩm.
            var hits = Physics2D.OverlapCircleAll(transform.position, Radius, pickupMask);
            foreach (var h in hits)
            {
                var dust = h.GetComponent<Dust>();
                if (dust == null) continue;
                dust.PullToward(transform.position);
                // Bụi trong phạm vi hút vẫn cần bay đến gần robot mới được tính.
                // Bình phương hai vế để tránh lấy căn.
                if (((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude <= collectDistance * collectDistance)
                {
                    stats.AddDust(dust.Value);
                    dust.ReturnToPool();
                }
            }
        }

        // Ẩn dòng hút khi hết hiệu lực. Đối tượng được giữ lại cho lần kích hoạt tiếp theo.
        void AnimateBoost()
        {
            if (BoostRemaining <= 0f)
            {
                if (boostFlow != null) boostFlow.gameObject.SetActive(false);
                return;
            }

            // Tạo hiệu ứng ở lần dùng đầu, các lần sau chỉ bật lại và thay đổi kích thước theo bán kính.
            if (boostFlow == null)
            {
                var effect = new GameObject("Magnet Boost Flow");
                effect.transform.SetParent(transform, false);
                boostFlow = effect.AddComponent<SuctionFlowEffect>();
            }

            boostFlow.gameObject.SetActive(true);
            // age là số giây đã dùng. Lấy mốc gần hơn giữa đầu và cuối để mở và thu hiệu ứng trong 1/8 giây.
            // Đường kính bằng hai lần bán kính, hệ số từ 0,5 tới 1 chỉ điều chỉnh hình vẽ.
            float age = boostDuration - BoostRemaining;
            float fade = Mathf.Clamp01(Mathf.Min(age, BoostRemaining) * 8f);
            float diameter = Radius * 2f;
            boostFlow.transform.localScale = Vector3.one * (diameter * Mathf.Lerp(0.5f, 1f, fade));
            boostFlow.Render(Radius * 0.48f, age * 1.65f, 1.4f);
        }

        // Tắt hình khi component không hoạt động để không còn vòng sáng treo trên robot.
        void OnDisable()
        {
            if (boostFlow != null) boostFlow.gameObject.SetActive(false);
        }
    }
}
