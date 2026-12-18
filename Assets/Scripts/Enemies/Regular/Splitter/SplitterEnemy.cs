using UnityEngine;

namespace VacuumSurvivor
{
    /// Cục tóc rối tách thành quái nhỏ khi chết. Quái con dùng ChaserEnemy nên không tiếp tục tách.
    public class SplitterEnemy : ChaserEnemy
    {
        [SerializeField] bool canSplit = true;
        [SerializeField] GameObject childPrefab;

        public GameObject ChildPrefab { get => childPrefab; set => childPrefab = value; }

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
