using UnityEngine;

namespace VacuumSurvivor
{
    /// Định kỳ lấy đế sạc từ pool. Giao diện dùng ActiveDock để chỉ hướng khi đế ở ngoài màn hình.
    public class DockSpawner : MonoBehaviour
    {
        [SerializeField] GameObject dockPrefab;
        // Mặc định cứ 30 giây thử đặt đế cách robot 4 đơn vị. Tuổi thọ của đế được cấu hình trên ChargingDock.
        [SerializeField] float interval = 30f;
        [SerializeField] float spawnRadius = 4f;

        GameObjectPool pool;
        float timer;
        Transform player;
        GameObject activeDock;

        public Transform ActiveDock => activeDock != null && activeDock.activeInHierarchy ? activeDock.transform : null;

        public void Configure(GameObject prefab) => dockPrefab = prefab;

        void Awake()
        {
            var holder = new GameObject("DockPool");
            holder.transform.SetParent(transform);
            pool = holder.AddComponent<GameObjectPool>();
            pool.Prefab = dockPrefab;
        }

        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.Current != GameManager.State.Playing) return;
            if (player == null) player = GameManager.Instance.Player;
            if (player == null) return;

            timer += Time.deltaTime;
            if (timer < interval) return;
            timer = 0f;

            // Chuẩn hóa để chỉ lấy hướng ngẫu nhiên. Sau khi tránh tường và đồ đạc, khoảng cách có thể nhỏ hơn spawnRadius.
            Vector2 pos = (Vector2)player.position + Random.insideUnitCircle.normalized * spawnRadius;
            if (RoomBounds.Instance != null) pos = RoomBounds.Instance.ClearPosition(pos, RoomBounds.RadiusOf(dockPrefab));
            var go = pool.Get(pos);
            go.GetComponent<ChargingDock>().Pool = pool;
            activeDock = go;
        }
    }
}
