using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Quái chết có cơ hội rơi thêm vật phẩm bên cạnh bụi. Mỗi vật phẩm được khởi tạo lại từ cùng một pool.
    /// </summary>
    public class PowerUpSpawner : MonoBehaviour
    {
        [SerializeField] GameObject powerUpPrefab;  // Mẫu dùng chung, đổi hình và hiệu ứng qua Init.
        // Xác suất mặc định mỗi lần là 5%.
        // Đây là phép thử độc lập nên 20 lần hạ quái vẫn có thể chưa rơi vật phẩm.
        [SerializeField] float dropChance = 0.05f;
        [SerializeField] float batteryAmount = 30f;  // Số đơn vị hồi ngay khi nhặt pin.
        [SerializeField] float bombRadius = 5f;  // Bán kính vụ nổ tính từ vị trí vật phẩm.
        [SerializeField] float bombDamage = 60f;  // Sát thương bom áp dụng cho từng mục tiêu trúng.
        [SerializeField] float lifetime = 12f;  // Số giây có thể nhặt trước khi vật phẩm tự biến mất.

        GameObjectPool pool;  // Kho các vật phẩm tạm thời.
        System.Random rng;  // Bộ sinh số ngẫu nhiên dùng cho cả tỉ lệ rơi và chọn loại.

        // VSBuild truyền mẫu khi dựng scene. Awake khởi tạo bộ sinh số và kho cho ván mới.
        public void Configure(GameObject prefab) => powerUpPrefab = prefab;

        void Awake()
        {
            rng = new System.Random();
            var holder = new GameObject("PowerUpPool");
            holder.transform.SetParent(transform);
            pool = holder.AddComponent<GameObjectPool>();
            pool.Prefab = powerUpPrefab;
        }

        // Đăng ký theo vòng đời spawner để mỗi cái chết tạo đúng một lần xét rơi.
        void OnEnable() => EnemyBase.EnemyDied += OnDied;
        void OnDisable() => EnemyBase.EnemyDied -= OnDied;

        // pos là vị trí quái chết. dustAmount thuộc chữ ký EnemyDied,
        // xác suất rơi ở đây chỉ phụ thuộc dropChance.
        void OnDied(Vector2 pos, int dustAmount)
        {
            if (powerUpPrefab == null) return;
            // Lần rút đầu quyết định có rơi hay không. Chỉ khi rơi mới rút số tiếp theo để chọn loại.
            if (!PowerUpRoll.ShouldDrop(rng.NextDouble(), dropChance)) return;

            if (RoomBounds.Instance != null) pos = RoomBounds.Instance.ClearPosition(pos, RoomBounds.RadiusOf(powerUpPrefab));
            var go = pool.Get(pos);
            var pu = go.GetComponent<PowerUp>();
            pu.Pool = pool;
            // Lấy số ngẫu nhiên thứ hai để chọn loại độc lập với lần xét rơi.
            // Ba loại chia đều khoảng từ 0 đến 1.
            pu.Init(PowerUpRoll.Pick(rng.NextDouble()), batteryAmount, bombRadius, bombDamage, lifetime);
        }
    }
}
