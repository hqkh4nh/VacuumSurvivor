using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace VacuumSurvivor
{
    /// Wave curve, boss, layout and survival timer for a campaign room.
    [System.Serializable]
    public class LevelConfig
    {
        public string name = "Phòng khách";
        public WaveData waves;
        public GameObject bossPrefab;
        public float duration = 180f;
    }

    /// Owns run state, the match clock and the win/lose transitions. Single instance per scene.
    public class GameManager : MonoBehaviour
    {
        public enum State { Playing, Paused, Won, Lost, Transition }

        public static GameManager Instance { get; private set; }

        // Standalone components can run without a manager in test scenes.
        public static bool IsPlaying => Instance == null || Instance.Current == State.Playing;

        // The upgrade panel freezes time while the run is still in State.Playing.
        public static bool AcceptsPlayerInput => IsPlaying && Time.timeScale > 0f;

        public State Current { get; private set; } = State.Playing;
        public float Elapsed { get; private set; }

        bool bossPhase;
        public bool BossPhase => bossPhase;

        [SerializeField] float sliceDuration = 180f;
        public float SliceDuration { get => sliceDuration; set => sliceDuration = value; }

        [SerializeField] LevelConfig[] levels;
        public void Configure(LevelConfig[] campaignLevels) => levels = campaignLevels;

        const float TransitionDuration = 2f;
        Campaign campaign;
        float transitionTimer;

        Transform player;
        public Transform Player
        {
            get
            {
                if (player == null)
                {
                    var pc = FindAnyObjectByType<PlayerController>();
                    if (pc != null) player = pc.transform;
                }
                return player;
            }
            set => player = value;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Time.timeScale = 1f;
            SetupCollisionMatrix();
        }

        void Start()
        {
            if (levels != null && levels.Length > 0)
            {
                campaign = new Campaign(levels.Length);
                ApplyLevel(campaign.Index);
            }
        }

        void Update()
        {
            // The between-level banner runs on unscaled time so it is unaffected by any timeScale.
            if (Current == State.Transition)
            {
                transitionTimer -= Time.unscaledDeltaTime;
                if (transitionTimer <= 0f)
                {
                    Current = State.Playing;
                    Time.timeScale = 1f;
                }
                return;
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) TogglePause();
            if (Current != State.Playing) return;
            Elapsed += Time.deltaTime;
            // Surviving the slice no longer wins outright: it summons the boss, and only killing
            // the boss wins.
            if (!bossPhase && SliceClock.IsCleared(Elapsed, sliceDuration))
            {
                bossPhase = true;
                GameEvents.RaiseBossPhase();
            }
        }

        public void TogglePause()
        {
            if (Current == State.Paused)
            {
                Current = State.Playing;
                Time.timeScale = 1f;
            }
            else if (Current == State.Playing && Time.timeScale > 0f)
            {
                Current = State.Paused;
                Time.timeScale = 0f;
            }
        }

        /// A boss just died. Advance to the next room (recharged, weapons kept) or, if that was the
        /// final boss, win the whole game.
        public void BossDefeated()
        {
            if (Current != State.Playing) return;
            if (campaign == null || !campaign.BossDefeated())
            {
                Win();
                return;
            }
            bossPhase = false;
            Elapsed = 0f;
            var stats = Player != null ? Player.GetComponent<PlayerStats>() : null;
            if (stats != null) stats.RechargeFull();
            Current = State.Transition;
            transitionTimer = TransitionDuration;
            Time.timeScale = 0f;
            ApplyLevel(campaign.Index);
        }

        void ApplyLevel(int index)
        {
            var cfg = levels[index];
            sliceDuration = cfg.duration;

            var spawner = FindAnyObjectByType<EnemySpawner>();
            if (spawner != null)
            {
                spawner.Reconfigure(cfg.waves, cfg.bossPrefab);
                spawner.ClearLive();
            }

            var room = RoomBounds.Instance;
            if (room != null)
            {
                room.SelectLayout(index);
                if (Player != null && Player.TryGetComponent<Rigidbody2D>(out var body))
                {
                    body.position = room.ClearPosition(body.position, RoomBounds.RadiusOf(body.gameObject));
                    body.linearVelocity = Vector2.zero;
                }
                MoveToClearPositions(room, FindObjectsByType<Dust>());
                MoveToClearPositions(room, FindObjectsByType<PowerUp>());
                MoveToClearPositions(room, FindObjectsByType<ChargingDock>());
            }

            GameEvents.RaiseLevelChanged(index, cfg.name);
        }

        // A new layout can put furniture on top of existing pickups and docks.
        static void MoveToClearPositions(RoomBounds room, Component[] items)
        {
            foreach (var item in items)
            {
                float radius = RoomBounds.RadiusOf(item.gameObject);
                item.transform.position = room.ClearPosition(item.transform.position, radius);
            }
        }

        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Win()
        {
            if (Current != State.Playing) return;
            Current = State.Won;
            Time.timeScale = 0f;
            RunTracker.Instance?.FinishRun(true);
            GameEvents.RaiseWon();
        }

        public void Lose()
        {
            if (Current != State.Playing) return;
            Current = State.Lost;
            Time.timeScale = 0f;
            RunTracker.Instance?.FinishRun(false);
            GameEvents.RaiseLost();
        }

        // Trash and dust pickups never physically collide; dust is gathered through triggers.
        static void SetupCollisionMatrix()
        {
            int enemy = LayerMask.NameToLayer("Enemy");
            int pickup = LayerMask.NameToLayer("Pickup");
            if (enemy >= 0 && pickup >= 0) Physics2D.IgnoreLayerCollision(pickup, enemy, true);
        }
    }
}
