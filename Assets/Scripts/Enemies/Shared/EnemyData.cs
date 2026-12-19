using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Asset chứa chỉ số dùng chung của một loại quái.
    /// Chỉnh ở Inspector để nhiều prefab có thể dùng cùng lớp hành vi.
    /// Máu còn lại của từng con được lưu riêng trong Health.
    /// </summary>
    [CreateAssetMenu(menuName = "VacuumSurvivor/Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string enemyName = "Enemy";  // Tên loại quái, giúp nhận diện pool trong Hierarchy.
        public float maxHealth = 10f;  // Máu khởi tạo riêng cho từng con khi được bật.
        public float moveSpeed = 1.8f;  // Tốc độ di chuyển cơ bản theo đơn vị thế giới mỗi giây.
        public float contactDamage = 5f;  // Số pin muốn trừ sau một lần tiếp xúc hợp lệ.
        public int dustValue = 1;  // Lượng bụi đề nghị thả khi chết. DustSpawner giới hạn số hạt.
        public Color bodyColor = new Color(0.545f, 0.545f, 0.62f);  // Màu nhân lên sprite ở trạng thái thường.
        public Color hitFlashColor = Color.white;  // Màu lóe tạm thời khi trúng đòn.
        public int bodyPixels = 44;  // Kích thước ảnh tính bằng pixel trong cấu hình đồ họa.

        [Header("Swarm (0 = spawn singly)")]
        public int swarmMin;  // Số con tối thiểu mỗi nhóm nếu bật sinh theo đàn.
        public int swarmMax;  // Cận trên của đàn, 0 để sinh từng con.

        [Header("Splitter only")]
        public bool splitsOnDeath;  // Cờ mô tả loại có thể tách. SplitterEnemy còn dùng canSplit trên prefab.
        public EnemyData splitInto;  // Loại con cần lấy từ pool khi quái mẹ bị hạ.
        public int splitCount = 2;  // Số con tạo ra nếu được phép tách.

        [Header("Dasher only")]
        public float aimTime = 1f;  // Số giây báo trước khi lao.
        public float dashSpeed = 9f;  // Tốc độ lao, tách riêng với tốc độ đuổi thông thường.
        public float dashDuration = 0.5f;  // Thời gian duy trì vận tốc lao.
        public float recoverTime = 0.6f;  // Thời gian đứng nghỉ trước chu kỳ tiếp theo.

        [Header("Hazard only")]
        public float lifetime;  // 0 nghĩa là không tự biến mất theo thời gian.
        public bool indestructible;  // Bật để bỏ qua sát thương như chướng ngại LEGO.

        [Header("Snake only")]
        public float rootDuration = 1f;  // Số giây giữ chân robot sau khi chạm dây sạc.
        public float weaveAmp = 0.6f;  // Hệ số lệch ngang so với hướng đuổi thẳng.
        public float weaveFreq = 6f;  // Tốc độ thay đổi pha lượn, tính bằng radian mỗi giây.
    }
}
