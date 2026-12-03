using System;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Presentation only. Disable this component on HUD.prefab to use the original text HUD.
    public sealed class LoadoutHUD : MonoBehaviour
    {
        [Serializable]
        sealed class WeaponSlot
        {
            public WeaponKind kind;
            public CanvasGroup group;
            public Text level;
            [NonSerialized] public WeaponBase weapon;
        }

        [Serializable]
        sealed class AbilitySlot
        {
            public Image frame;
            public Outline border;
            public Image icon;
            public Image cooldown;
            public Text seconds;
            int lastSecond = -1;

            public void Display(float remaining, float duration, bool active)
            {
                bool waiting = remaining > 0f && !active;
                cooldown.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
                cooldown.enabled = waiting;
                frame.color = new Color(0.055f, 0.12f, 0.135f, 0.96f);
                border.effectColor = active ? new Color(1f, 0.8f, 0.32f)
                    : waiting ? new Color(0.17f, 0.27f, 0.28f, 0.75f) : new Color(0.32f, 0.58f, 0.51f, 0.75f);
                icon.color = waiting ? new Color(0.6f, 0.68f, 0.7f) : Color.white;
                int number = waiting ? Mathf.CeilToInt(remaining) : 0;
                if (number != lastSecond)
                {
                    lastSecond = number;
                    seconds.text = number > 0 ? number.ToString() : "";
                }
            }
        }

        [SerializeField] GameObject iconRoot;
        [SerializeField] GameObject[] legacy = Array.Empty<GameObject>();
        [SerializeField] WeaponSlot[] weapons = Array.Empty<WeaponSlot>();
        [SerializeField] AbilitySlot dash;
        [SerializeField] AbilitySlot boost;

        PlayerController controller;
        PlayerMagnet magnet;

        void Awake() => SetPresentation(isActiveAndEnabled);

        void OnEnable()
        {
            SetPresentation(true);
            RefreshWeapons();
            GameEvents.WeaponsChanged += OnWeaponsChanged;
        }

        void OnDisable()
        {
            GameEvents.WeaponsChanged -= OnWeaponsChanged;
            SetPresentation(false);
        }

        void SetPresentation(bool icons)
        {
            if (iconRoot != null) iconRoot.SetActive(icons);
            foreach (var item in legacy)
                if (item != null) item.SetActive(!icons);
        }

        void Start()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;
            controller = player.GetComponent<PlayerController>();
            magnet = player.GetComponent<PlayerMagnet>();
            var equipped = player.GetComponentsInChildren<WeaponBase>(true);
            foreach (var slot in weapons)
                foreach (var weapon in equipped)
                    if (slot.kind == weapon.Kind) { slot.weapon = weapon; break; }
            RefreshWeapons();
        }

        void OnWeaponsChanged(string _) => RefreshWeapons();

        void RefreshWeapons()
        {
            foreach (var slot in weapons)
            {
                bool owned = slot.weapon != null && slot.weapon.Owned;
                slot.group.alpha = owned ? 1f : 0.28f;
                slot.level.text = owned ? $"Lv {slot.weapon.Level}" : "";
            }
        }

        void Update()
        {
            if (controller != null)
                dash.Display(controller.IsDashing ? 0f : controller.DashCooldownRemaining,
                    controller.DashCooldown, controller.IsDashing);
            if (magnet != null)
            {
                bool active = magnet.BoostRemaining > 0f;
                boost.Display(active ? magnet.BoostRemaining : magnet.BoostCooldownRemaining,
                    active ? magnet.BoostDuration : magnet.BoostCooldown, active);
            }
        }
    }
}
