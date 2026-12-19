using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Một đợt quy định thời điểm bắt đầu, khoảng cách giữa hai lần sinh,
    /// số quái tối đa và danh sách loại quái.
    /// </summary>
    [System.Serializable]
    public class WaveEntry
    {
        public float startTime;  // Mốc bắt đầu đợt tính từ lúc vào phòng, đơn vị giây.
        public float spawnInterval = 1f;  // Khoảng chờ giữa hai lần thử sinh của đợt.
        public int maxAlive = 25;  // Khi bộ đếm đạt mức này, spawner chờ có chỗ trống.
        public EnemyData[] types;  // Các loại có thể bốc ngẫu nhiên trong đợt hiện tại.
    }

    /// <summary>
    /// Asset lưu các đợt của một phòng.
    /// LevelConfig tham chiếu asset này để EnemySpawner đổi lịch khi qua phòng.
    /// </summary>
    [CreateAssetMenu(menuName = "VacuumSurvivor/Wave")]
    public class WaveData : ScriptableObject
    {
        public WaveEntry[] entries;  // Danh sách mốc để WaveSchedule chọn đợt theo đồng hồ phòng.
    }
}
