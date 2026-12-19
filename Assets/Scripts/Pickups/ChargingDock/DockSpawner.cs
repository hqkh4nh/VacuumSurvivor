using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Định kỳ lấy đế sạc từ pool. Giao diện dùng ActiveDock để chỉ hướng khi đế ở ngoài màn hình.
    /// </summary>
    public class DockSpawner : MonoBehaviour
    {
        [SerializeField] GameObject dockPrefab;  // Mẫu đế dùng chung cho các lần xuất hiện.
        // Mặc định cứ 30 giây thử đặt đế cách robot 4 đơn vị. Tuổi thọ của đế được cấu hình trên ChargingDock.
        [SerializeField] float interval = 30f;
        [SerializeField] float spawnRadius = 4f;  // Khoảng cách dự kiến từ robot đến đế trước khi tránh tường.

        GameObjectPool pool;  // Nhóm đế có thể tái sử dụng.
        float timer;  // Thời gian tích lũy để so với interval, tính bằng giây.
        Transform player;  // Tâm dùng chọn hướng sinh đế.
        GameObject activeDock;  // Đối tượng gần nhất đã lấy ra khỏi pool.

        // Chỉ trả Transform khi đế còn hoạt động để HUD không chỉ vào vị trí của đế đã thu hồi.
        public Transform ActiveDock => activeDock != null && activeDock.activeInHierarchy ? activeDock.transform : null;

        // VSBuild gán mẫu cho spawner trước khi vào trận.
        public void Configure(GameObject prefab) => dockPrefab = prefab;

        // Tạo pool riêng dưới đối tượng sinh đế để chỉ tái sử dụng đúng prefab.
        void Awake()
        {
            var holder = new GameObject("DockPool");
            holder.transform.SetParent(transform);
            pool = holder.AddComponent<GameObjectPool>();
            pool.Prefab = dockPrefab;
        }

        // Tích lũy thời gian trong lúc chơi, tìm robot khi cần rồi lấy đế từ pool tại điểm trống đã chọn.
        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.Current != GameManager.State.Playing) return;
            if (player == null) player = GameManager.Instance.Player;
            if (player == null) return;

            timer += Time.deltaTime;
            if (timer < interval) return;
            timer = 0f;

            // Chuẩn hóa để chỉ lấy hướng ngẫu nhiên.
            // Sau khi tránh tường và đồ đạc, khoảng cách có thể nhỏ hơn spawnRadius.
            Vector2 pos = (Vector2)player.position + Random.insideUnitCircle.normalized * spawnRadius;
            if (RoomBounds.Instance != null) pos = RoomBounds.Instance.ClearPosition(pos, RoomBounds.RadiusOf(dockPrefab));
            var go = pool.Get(pos);
            go.GetComponent<ChargingDock>().Pool = pool;
            activeDock = go;
        }
    }
}
