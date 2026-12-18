using UnityEngine;

namespace VacuumSurvivor
{
    /// Một đợt quy định thời điểm bắt đầu, khoảng cách giữa hai lần sinh, số quái tối đa và danh sách loại quái.
    [System.Serializable]
    public class WaveEntry
    {
        public float startTime;
        public float spawnInterval = 1f;
        public int maxAlive = 25;
        public EnemyData[] types;
    }

    /// Asset lưu các đợt của một phòng. LevelConfig tham chiếu asset này để EnemySpawner đổi lịch khi qua phòng.
    [CreateAssetMenu(menuName = "VacuumSurvivor/Wave")]
    public class WaveData : ScriptableObject
    {
        public WaveEntry[] entries;
    }
}
