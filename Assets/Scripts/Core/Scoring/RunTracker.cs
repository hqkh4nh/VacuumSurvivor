using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Cộng dồn thống kê xuyên suốt các phòng. EndScreen đọc Last sau khi GameManager chốt kết quả.
    /// </summary>
    public class RunTracker : MonoBehaviour
    {
        public static RunTracker Instance { get; private set; }  // Màn kết quả tra thống kê của ván từ đây.

        int kills;  // Mỗi lần nhận EnemyDied cộng một mạng.
        int dust;  // Cộng theo giá trị bụi nhặt được, không giảm khi lên cấp.
        float seconds;  // Giữ phần lẻ qua từng khung, chỉ làm tròn xuống lúc chốt.

        public RunStats Last { get; private set; }  // Bản thống kê cuối cùng để đọc lại khi đã dừng game.
        public int Level { get; private set; }  // Cấp robot ghi nhận lúc kết thúc.
        bool hasResult;  // Chặn nhiều lệnh kết thúc cùng ghi điểm cho một ván.

        // Chỉ một đối tượng đếm thống kê trong scene, tránh cùng một mạng hạ gục được xử lý nhiều lần.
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

        // Gỡ hai đăng ký static khi rời scene để lượt sau chỉ còn bộ đếm mới.
        void OnDisable()
        {
            EnemyBase.EnemyDied -= OnEnemyDied;
            GameEvents.DustCollected -= OnDustCollected;
        }

        // deltaTime bằng 0 khi chọn nâng cấp.
        // Đồng hồ này không đặt lại khi sang phòng như GameManager.Elapsed.
        void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.Current == GameManager.State.Playing)
                seconds += Time.deltaTime;
        }

        // pos và droppedDust mô tả điểm rơi và lượng rơi. RunTracker chỉ tăng số mạng ở đây.
        // Chỉ khi robot thực sự nhặt được bụi mới tăng tổng bụi.
        void OnEnemyDied(Vector2 pos, int droppedDust) => kills++;
        void OnDustCollected(int amount) => dust += amount;

        // Chặn ghi điểm hai lần, lấy số giây tròn rồi ghép kết quả vào bảng đã lưu.
        public void FinishRun(bool won)
        {
            if (hasResult) return;
            Level = PlayerLevel();
            Last = new RunStats { dust = dust, kills = kills, seconds = Mathf.FloorToInt(seconds) };
            hasResult = true;
            // Lượt dùng phím demo vẫn có Last và Level cho màn kết quả,
            // nhưng dừng trước khi ghi bảng xếp hạng.
            if (GameManager.Instance != null && GameManager.Instance.UsedDemoShortcuts) return;

            var entry = new HighScoreEntry
            {
                score = Last.Score(won),
                seconds = Last.seconds,
                level = Level,
                date = System.DateTime.Now.ToString("yyyy-MM-dd"),
            };
            SaveSystem.Save(HighScoreTable.Insert(SaveSystem.Load(), entry));
        }

        // Lấy cấp từ PlayerStats ở thời điểm kết thúc.
        // Nếu thử riêng scene và thiếu robot thì dùng cấp đầu tiên.
        static int PlayerLevel()
        {
            var p = GameManager.Instance != null ? GameManager.Instance.Player : null;
            var stats = p != null ? p.GetComponent<PlayerStats>() : null;
            return stats != null ? stats.Level : 1;
        }
    }
}
