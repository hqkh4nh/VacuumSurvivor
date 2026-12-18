using UnityEngine;

namespace VacuumSurvivor
{
    /// Quái chết có cơ hội rơi thêm vật phẩm bên cạnh bụi. Mỗi vật phẩm được khởi tạo lại từ cùng một pool.
    public class PowerUpSpawner : MonoBehaviour
    {
        [SerializeField] GameObject powerUpPrefab;
        // Xác suất mặc định mỗi lần là 5%. Đây là phép thử độc lập nên 20 lần hạ quái vẫn có thể chưa rơi vật phẩm.
        [SerializeField] float dropChance = 0.05f;
        [SerializeField] float batteryAmount = 30f;
        [SerializeField] float bombRadius = 5f;
        [SerializeField] float bombDamage = 60f;
        [SerializeField] float lifetime = 12f;

        GameObjectPool pool;
        System.Random rng;

        public void Configure(GameObject prefab) => powerUpPrefab = prefab;

        void Awake()
        {
            rng = new System.Random();
            var holder = new GameObject("PowerUpPool");
            holder.transform.SetParent(transform);
            pool = holder.AddComponent<GameObjectPool>();
            pool.Prefab = powerUpPrefab;
        }

        void OnEnable() => EnemyBase.EnemyDied += OnDied;
        void OnDisable() => EnemyBase.EnemyDied -= OnDied;

        void OnDied(Vector2 pos, int dustAmount)
        {
            if (powerUpPrefab == null) return;
            // Lần rút đầu quyết định có rơi hay không. Chỉ khi rơi mới rút số tiếp theo để chọn loại.
            if (!PowerUpRoll.ShouldDrop(rng.NextDouble(), dropChance)) return;

            if (RoomBounds.Instance != null) pos = RoomBounds.Instance.ClearPosition(pos, RoomBounds.RadiusOf(powerUpPrefab));
            var go = pool.Get(pos);
            var pu = go.GetComponent<PowerUp>();
            pu.Pool = pool;
            pu.Init(PowerUpRoll.Pick(rng.NextDouble()), batteryAmount, bombRadius, bombDamage, lifetime);
        }
    }
}
