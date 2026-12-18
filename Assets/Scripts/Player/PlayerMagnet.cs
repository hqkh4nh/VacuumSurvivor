using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// Hút bụi để lên cấp. SuctionWeapon xử lý sát thương lên địch riêng.
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerMagnet : MonoBehaviour
    {
        [SerializeField] float baseRadius = 1.5f;
        [SerializeField] float collectDistance = 0.35f;
        [SerializeField, Min(0.1f)] float boostDuration = 2.5f;
        [SerializeField, Min(0.1f)] float boostCooldown = 12f;
        [SerializeField, Min(0f)] float bonusRadius = 3.5f;

        public float RadiusMultiplier { get; set; } = 1f;
        // Với hệ số 1, phím E tăng bán kính mặc định từ 1,5 lên 5 trong 2,5 giây.
        public float Radius => baseRadius * RadiusMultiplier + (BoostRemaining > 0f ? bonusRadius : 0f);
        public float BoostDuration => boostDuration;
        public float BoostCooldownDuration => boostCooldown;
        public float BoostRemaining => Mathf.Max(0f, boostUntil - Time.time);
        public float BoostCooldownRemaining => Mathf.Max(0f, boostReadyAt - Time.time);

        int pickupMask;
        PlayerStats stats;
        SuctionFlowEffect boostFlow;
        float boostUntil;
        float boostReadyAt;

        /// Tăng phạm vi khi bật E và giảm hồi chiêu một giây, giữ thời gian hồi ít nhất bằng thời lượng hiệu ứng.
        public void UpgradeBoost(float radius)
        {
            bonusRadius += radius;
            boostCooldown = Mathf.Max(boostDuration, boostCooldown - 1f);
            boostReadyAt -= 1f;
        }

        /// Tính cả hai mốc từ thời điểm kích hoạt. Hồi chiêu đã chạy trong lúc kỹ năng có hiệu lực.
        public bool TryTriggerBoost()
        {
            if (!GameManager.AcceptsPlayerInput) return false;
            if (BoostCooldownRemaining > 0f || BoostRemaining > 0f) return false;

            boostUntil = Time.time + boostDuration;
            boostReadyAt = Time.time + boostCooldown;
            WorldFeedback.Pickup(transform.position, new Color(0.45f, 0.82f, 0.98f));
            return true;
        }

        void Awake()
        {
            pickupMask = LayerMask.GetMask("Pickup");
            stats = GetComponent<PlayerStats>();
        }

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
                // Bụi trong phạm vi hút vẫn cần bay đến gần robot mới được tính. Bình phương hai vế để tránh lấy căn.
                if (((Vector2)h.transform.position - (Vector2)transform.position).sqrMagnitude <= collectDistance * collectDistance)
                {
                    stats.AddDust(dust.Value);
                    dust.ReturnToPool();
                }
            }
        }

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
            float age = boostDuration - BoostRemaining;
            float fade = Mathf.Clamp01(Mathf.Min(age, BoostRemaining) * 8f);
            float diameter = Radius * 2f;
            boostFlow.transform.localScale = Vector3.one * (diameter * Mathf.Lerp(0.5f, 1f, fade));
            boostFlow.Render(Radius * 0.48f, age * 1.65f, 1.4f);
        }

        void OnDisable()
        {
            if (boostFlow != null) boostFlow.gameObject.SetActive(false);
        }
    }
}
