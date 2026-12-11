using UnityEngine;
using UnityEngine.InputSystem;

namespace VacuumSurvivor
{
    /// Pulls nearby dust toward the robot and collects it. The radius grows with the Nam châm
    /// upgrade via RadiusMultiplier.
    [RequireComponent(typeof(PlayerStats))]
    public class PlayerMagnet : MonoBehaviour
    {
        [SerializeField] float baseRadius = 1.5f;
        [SerializeField] float collectDistance = 0.35f;
        [SerializeField, Min(0.1f)] float boostDuration = 2.5f;
        [SerializeField, Min(0.1f)] float boostCooldown = 12f;
        [SerializeField, Min(0f)] float bonusRadius = 3.5f;

        public float RadiusMultiplier { get; set; } = 1f;
        public float Radius => baseRadius * RadiusMultiplier + (BoostRemaining > 0f ? bonusRadius : 0f);
        public float BoostDuration => boostDuration;
        public float BoostCooldownDuration => boostCooldown;
        public float BoostRemaining => Mathf.Max(0f, boostUntil - Time.time);
        public float BoostCooldownRemaining => Mathf.Max(0f, boostReadyAt - Time.time);
        public float BoostCooldown => boostCooldown;

        int pickupMask;
        PlayerStats stats;
        SuctionFlowEffect boostFlow;
        float boostUntil;
        float boostReadyAt;

        /// Expands the boosted radius and reduces its recharge.
        public void UpgradeBoost(float radius)
        {
            bonusRadius += radius;
            boostCooldown = Mathf.Max(boostDuration, boostCooldown - 1f);
            boostReadyAt -= 1f;
        }

        /// Activates the temporary suction boost if off cooldown.
        public bool TryTriggerBoost()
        {
            if (Time.timeScale == 0f ||
                (GameManager.Instance != null && GameManager.Instance.Current != GameManager.State.Playing))
                return false;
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
            if (Time.timeScale == 0f ||
                (GameManager.Instance != null && GameManager.Instance.Current != GameManager.State.Playing)) return;

            if (Keyboard.current?.eKey.wasPressedThisFrame == true) TryTriggerBoost();

            AnimateBoost();
            var hits = Physics2D.OverlapCircleAll(transform.position, Radius, pickupMask);
            foreach (var h in hits)
            {
                var dust = h.GetComponent<Dust>();
                if (dust == null) continue;
                dust.PullToward(transform.position);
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
