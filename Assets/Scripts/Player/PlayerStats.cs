using UnityEngine;

namespace VacuumSurvivor
{
    /// The robot's battery (its health). Drains continuously, loses charge on trash contact with
    /// a brief invulnerability window, recharges on the dock, and ends the run when empty.
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] float maxBattery = 100f;
        [SerializeField] float drainPerSecond = 0.25f;
        [SerializeField] float invulnerability = 0.4f;

        BatteryModel battery;
        PlayerController controller;
        float lastHitTime = -999f;

        public float Battery => battery.Current;
        public float MaxBattery => battery.Max;
        public float Percent => battery.Max > 0f ? battery.Current / battery.Max : 0f;

        readonly LevelProgress progress = new LevelProgress();
        public int Level => progress.Level;
        public int Dust => progress.Dust;
        public int DustForNext => progress.DustForNext;

        void Awake()
        {
            battery = new BatteryModel(maxBattery);
            controller = GetComponent<PlayerController>();
        }

        void Start()
        {
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            GameEvents.RaiseDust(progress.Dust, progress.DustForNext);
        }

        void Update()
        {
            if (!IsPlaying) return;
            battery.Tick(Time.deltaTime, drainPerSecond);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            if (battery.IsDead) Die();
        }

        public void TakeContactDamage(float amount) => TryTakeContactDamage(amount);

        internal bool TryTakeContactDamage(float amount)
        {
            if (!IsPlaying || (controller != null && controller.IsDashing) ||
                Time.time - lastHitTime < invulnerability) return false;
            lastHitTime = Time.time;
            battery.Damage(amount);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
            GameEvents.RaisePlayerHurt();
            WorldFeedback.Hit(transform.position, Vector2.up, new Color(1f, 0.64f, 0.55f), 1.25f);
            if (battery.IsDead) Die();
            return true;
        }

        public void Charge(float perSecond)
        {
            battery.Charge(Time.deltaTime, perSecond);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        public void RechargeFull()
        {
            battery.RechargeFull();
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        public void AddBattery(float amount)
        {
            battery.Add(amount);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        public void AddMaxBattery(float amount)
        {
            battery.AddMax(amount, true);
            GameEvents.RaiseBattery(battery.Current, battery.Max);
        }

        public void AddDust(int amount)
        {
            if (amount <= 0) return;
            int gained = progress.AddDust(amount);
            GameEvents.RaiseDustCollected(amount);
            GameEvents.RaiseDust(progress.Dust, progress.DustForNext);
            for (int i = 0; i < gained; i++) GameEvents.RaisePlayerLevel(progress.Level);
        }

        static bool IsPlaying =>
            GameManager.Instance == null || GameManager.Instance.Current == GameManager.State.Playing;

        void Die()
        {
            if (GameManager.Instance != null) GameManager.Instance.Lose();
        }
    }
}
