using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Dựa vào đồng hồ của phòng để chọn đợt quái.
    /// Mỗi EnemyData có một pool cho quái thường và quái do boss gọi.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] WaveData waves;  // Lịch đợt quái của phòng hiện tại.
        [SerializeField] GameObject[] enemyPrefabs;  // Nguồn tạo pool cho từng loại quái thường và quái con.
        [SerializeField] GameObject bossPrefab;  // Mẫu được tạo một lần khi nhận sự kiện gọi boss.
        [SerializeField] float spawnRadius = 8f;  // Khoảng cách mong muốn tính từ robot đến điểm sinh.

        // Tra kho đúng loại quái bằng tài nguyên EnemyData.
        readonly Dictionary<EnemyData, GameObjectPool> pools = new Dictionary<EnemyData, GameObjectPool>();
        int activeCount;  // Số quái đang hoạt động do các pool thuộc spawner này cấp.
        float timer;  // Số giây tích lũy kể từ lần sinh theo đợt trước.
        bool bossPhase;  // Khi bật, ngừng sinh theo lịch đợt thường.
        Transform player;  // Tâm dùng chọn hướng sinh và khoảng cách đến robot.

        public int ActiveCount => activeCount;  // Cho hệ thống khác đọc số quái đang tính vào bộ đếm.
        internal EnemyBase Boss { get; private set; }  // Boss hiện tại để phím demo 6 có thể hạ đúng đối tượng.

        // VSBuild truyền lịch phòng đầu, danh sách mẫu và boss. Các phòng sau đổi lịch bằng Reconfigure.
        public void Configure(WaveData waveData, GameObject[] prefabs, GameObject boss = null)
        {
            waves = waveData;
            enemyPrefabs = prefabs;
            bossPrefab = boss;
        }

        /// <summary>
        /// Khi chuyển phòng, thay lịch sinh và prefab boss, đặt lại bộ đếm nhưng giữ các pool đã tạo.
        /// </summary>
        public void Reconfigure(WaveData waveData, GameObject boss)
        {
            waves = waveData;
            bossPrefab = boss;
            bossPhase = false;
            Boss = null;  // Bỏ tham chiếu phòng trước, đợi OnBossPhase tạo boss mới.
            timer = 0f;
        }

        /// <summary>
        /// Thu hồi trực tiếp để dọn phòng cũ mà không phát EnemyDied, tránh cộng điểm hoặc rơi đồ.
        /// </summary>
        public void ClearLive()
        {
            foreach (var e in FindObjectsByType<EnemyBase>())
            {
                if (e.Pool != null) e.Pool.Return(e.gameObject);
                else e.gameObject.SetActive(false);
            }
            activeCount = 0;
        }

        // Dùng EnemyData làm khóa. Nếu nhiều đợt có cùng loại quái thì chỉ cần tạo và chuẩn bị sẵn một pool.
        void Awake()
        {
            foreach (var prefab in enemyPrefabs)
            {
                var data = prefab.GetComponent<EnemyBase>().Data;
                if (data == null || pools.ContainsKey(data)) continue;
                var holder = new GameObject("Pool_" + data.enemyName);
                holder.transform.SetParent(transform);
                var pool = holder.AddComponent<GameObjectPool>();
                pool.Prefab = prefab;
                pool.Prewarm();
                pools[data] = pool;
            }
            EnemyBase.SpawnRequest = SpawnAt;
        }

        // Lắng nghe pha boss và thông báo hoàn trả. Đặt SpawnAt làm hàm để boss hoặc quái tách gọi thêm quái.
        void OnEnable()
        {
            EnemyBase.EnemyReturned += OnEnemyReturned;
            GameEvents.BossPhase += OnBossPhase;
        }

        // Gỡ các sự kiện và chỉ xóa SpawnRequest nếu nó vẫn trỏ về spawner này.
        void OnDisable()
        {
            EnemyBase.EnemyReturned -= OnEnemyReturned;
            GameEvents.BossPhase -= OnBossPhase;
            if (EnemyBase.SpawnRequest == SpawnAt) EnemyBase.SpawnRequest = null;
        }

        // Dừng sinh quái theo đợt và tạo boss một lần. Quái đang sống vẫn còn tới khi bị hạ hoặc đổi phòng.
        void OnBossPhase()
        {
            bossPhase = true;
            if (bossPrefab == null) return;
            if (player == null && GameManager.Instance != null) player = GameManager.Instance.Player;
            Vector2 position = player != null ? RingPosition(RoomBounds.RadiusOf(bossPrefab)) : Vector2.zero;
            if (RoomBounds.Instance != null) position = RoomBounds.Instance.ClearPosition(position, RoomBounds.RadiusOf(bossPrefab));
            // Tạo boss riêng và giữ component gốc. Boss không tăng activeCount như các quái lấy từ pool.
            Boss = Instantiate(bossPrefab, position, Quaternion.identity).GetComponent<EnemyBase>();
        }

        // Chỉ giảm bộ đếm cho đối tượng thuộc đúng pool của spawner này.
        void OnEnemyReturned(EnemyBase enemy)
        {
            if (!pools.TryGetValue(enemy.Data, out var pool) || enemy.Pool != pool) return;
            activeCount--;
            if (activeCount < 0) activeCount = 0;
        }

        // Thử sinh theo đợt trong trạng thái Playing.
        // Thoát sớm nếu đã có boss hoặc chưa đủ dữ liệu về robot và phòng.
        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.Current != GameManager.State.Playing) return;
            if (bossPhase) return;
            if (player == null) player = GameManager.Instance.Player;
            if (player == null || waves == null) return;

            // Chọn đợt theo số giây trong phòng.
            // Muốn sinh thêm phải đủ thời gian chờ và chưa chạm giới hạn maxAlive.
            var wave = WaveSchedule.Current(GameManager.Instance.Elapsed, waves.entries);
            if (wave == null || wave.types == null || wave.types.Length == 0) return;

            timer += Time.deltaTime;
            if (timer < wave.spawnInterval || activeCount >= wave.maxAlive) return;
            timer = 0f;

            // Chọn ngẫu nhiên một phần tử trong types. Tất cả các con cùng đợt sinh ngắn này dùng chung loại.
            var type = wave.types[Random.Range(0, wave.types.Length)];
            if (type == null) return;
            if (!pools.TryGetValue(type, out var pool)) return;
            float radius = RoomBounds.RadiusOf(pool.Prefab);
            // Random.Range với số nguyên loại cận trên, nên cộng 1 để có thể sinh đủ swarmMax con.
            int burst = type.swarmMax > 0 ? Random.Range(type.swarmMin, type.swarmMax + 1) : 1;
            for (int i = 0; i < burst && activeCount < wave.maxAlive; i++)
                SpawnAt(type, RingPosition(radius));
        }

        // Tính hình chữ nhật camera đang thấy để RoomGeometry
        // ưu tiên vị trí khuất nhưng vẫn nằm trong biên phòng.
        Vector2 RingPosition(float radius)
        {
            var room = RoomBounds.Instance;
            if (room != null)
            {
                var camera = Camera.main;
                // Khởi tạo vùng nhìn rỗng tại robot khi thiếu camera.
                // Nếu có, tính hai nửa kích thước từ orthographicSize và aspect.
                Rect view = new Rect((Vector2)player.position, Vector2.zero);
                if (camera != null)
                {
                    Vector2 halfView = new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize);
                    view = new Rect((Vector2)camera.transform.position - halfView, halfView * 2f);
                }
                return RoomGeometry.Spawn(room.Area, player.position, view, radius, spawnRadius, Random.Range(0f, 360f));
            }
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir == Vector2.zero) dir = Vector2.up;
            return (Vector2)player.position + dir * spawnRadius;
        }

        // Điểm tạo chung cho quái thường và quái con. Tránh đồ đạc trước khi bật đối tượng và tăng bộ đếm.
        public GameObject SpawnAt(EnemyData data, Vector2 pos)
        {
            if (!pools.TryGetValue(data, out var pool)) return null;
            if (RoomBounds.Instance != null) pos = RoomBounds.Instance.ClearPosition(pos, RoomBounds.RadiusOf(pool.Prefab));
            var obj = pool.Get(pos);
            obj.GetComponent<EnemyBase>().Pool = pool;
            activeCount++;
            return obj;
        }
    }
}
