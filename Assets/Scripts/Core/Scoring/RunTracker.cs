using UnityEngine;

namespace VacuumSurvivor
{
    /// Cộng dồn thống kê xuyên suốt các phòng. EndScreen đọc Last sau khi GameManager chốt kết quả.
    public class RunTracker : MonoBehaviour
    {
        public static RunTracker Instance { get; private set; }

        int kills;
        int dust;
        float seconds;

        public RunStats Last { get; private set; }
        public int Level { get; private set; }
        bool hasResult;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // Quái chết được tính ngay, còn bụi chỉ tính khi nhặt. Bụi rơi trên sàn có thể chưa được thu.
        void OnEnable()
        {
            EnemyBase.EnemyDied += OnEnemyDied;
            GameEvents.DustCollected += OnDustCollected;
        }

        void OnDisable()
        {
            EnemyBase.EnemyDied -= OnEnemyDied;
            GameEvents.DustCollected -= OnDustCollected;
        }

        // deltaTime bằng 0 khi chọn nâng cấp. Đồng hồ này không đặt lại khi sang phòng như GameManager.Elapsed.
        void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.Current == GameManager.State.Playing)
                seconds += Time.deltaTime;
        }

        void OnEnemyDied(Vector2 pos, int droppedDust) => kills++;
        void OnDustCollected(int amount) => dust += amount;

        // Chặn ghi điểm hai lần, lấy số giây tròn rồi ghép kết quả vào bảng đã lưu.
        public void FinishRun(bool won)
        {
            if (hasResult) return;
            Level = PlayerLevel();
            Last = new RunStats { dust = dust, kills = kills, seconds = Mathf.FloorToInt(seconds) };
            hasResult = true;

            var entry = new HighScoreEntry
            {
                score = Last.Score(won),
                seconds = Last.seconds,
                level = Level,
                date = System.DateTime.Now.ToString("yyyy-MM-dd"),
            };
            SaveSystem.Save(HighScoreTable.Insert(SaveSystem.Load(), entry));
        }

        static int PlayerLevel()
        {
            var p = GameManager.Instance != null ? GameManager.Instance.Player : null;
            var stats = p != null ? p.GetComponent<PlayerStats>() : null;
            return stats != null ? stats.Level : 1;
        }
    }
}
