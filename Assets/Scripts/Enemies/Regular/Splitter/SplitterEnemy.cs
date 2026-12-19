using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Cục tóc rối tách thành quái nhỏ khi chết. Quái con dùng ChaserEnemy nên không tiếp tục tách.
    /// </summary>
    public class SplitterEnemy : ChaserEnemy
    {
        [SerializeField] bool canSplit = true;  // Cờ quyết định lần chết này có sinh con hay không.
        [SerializeField] GameObject childPrefab;  // Mẫu dự phòng nếu không gọi được hệ thống sinh theo EnemyData.

        // Cho phép công cụ dựng prefab gắn quái con.
        public GameObject ChildPrefab { get => childPrefab; set => childPrefab = value; }

        // Tạo con trong vùng bán kính 0,3 quanh vị trí chết trước khi base.Die trả quái mẹ về pool.
        protected override void Die()
        {
            int n = SplitLogic.ChildCount(canSplit, data.splitCount);
            for (int i = 0; i < n; i++)
                SpawnChild((Vector2)transform.position + Random.insideUnitCircle * 0.3f);
            base.Die();
        }

        // Ưu tiên lấy con từ pool dùng chung qua SpawnRequest khi đã có spawner và loại quái con.
        void SpawnChild(Vector2 pos)
        {
            if (SpawnRequest != null && data.splitInto != null) SpawnRequest(data.splitInto, pos);
            else if (childPrefab != null) Instantiate(childPrefab, pos, Quaternion.identity);
        }
    }
}
