using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Đế sạc tạm thời. Robot ở trên đế được nạp pin, chạy chậm lại và tăng sức mạnh vũ khí hút.
    /// </summary>
    public class ChargingDock : MonoBehaviour
    {
        // Mặc định mỗi giây sạc 15 pin.
        // Hệ số 0,3 giữ 30% tốc độ di chuyển và hệ số 2 nhân đôi tầm cùng DPS của lực hút.
        [SerializeField] float chargePerSecond = 15f;
        [SerializeField] float slowMultiplier = 0.3f;  // Robot chỉ đi với 30% tốc độ thường khi sạc.
        [SerializeField] float overdrive = 2f;  // Hệ số tăng cường vũ khí hút khi đứng trên đế.
        // Đế tồn tại 20 giây tính từ lúc xuất hiện. Ba giây cuối mờ dần để báo sắp hết hạn.
        [SerializeField] float lifetime = 20f;
        [SerializeField] float fadeTime = 3f;  // Số giây cuối dùng để báo đế sắp biến mất.

        public GameObjectPool Pool { get; set; }  // Nơi nhận lại đế khi đã hết thời gian tồn tại.

        SpriteRenderer sr;  // Bộ vẽ của đế, dùng để làm mờ khi sắp hết hạn.
        Color baseColor;  // Màu và độ đục cần khôi phục ở lần xuất hiện sau.
        GameObject occupant;  // Robot đang được sạc để gỡ đúng hiệu ứng khi rời đế.
        float age;  // Số giây kể từ khi đế được bật lại.

        // Ghi nhớ màu gốc trước khi có thay đổi độ đục ở cuối vòng đời.
        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        // Đế có thể vừa mờ đi ở lần dùng trước. Khôi phục màu và xóa người sử dụng cũ khi lấy ra từ pool.
        void OnEnable()
        {
            age = 0f;
            occupant = null;
            if (sr != null) sr.color = baseColor;
        }

        // Đếm theo giờ chơi. Đế mặc định tồn tại 20 giây, bắt đầu mờ sau giây 17 và được thu hồi khi hết hạn.
        void Update()
        {
            age += Time.deltaTime;

            if (sr != null && age > lifetime - fadeTime)
            {
                float t = Mathf.InverseLerp(lifetime, lifetime - fadeTime, age);  // t giảm từ 1 về 0 trong lúc mờ.
                var c = baseColor; c.a = baseColor.a * t; sr.color = c;
            }

            if (age >= lifetime) ReleaseAndDespawn();
        }

        // Trigger gọi theo bước vật lý khi robot còn đứng trên đế. Chỉ phát âm báo một lần lúc mới vào.
        void OnTriggerStay2D(Collider2D other)
        {
            var stats = other.GetComponent<PlayerStats>();
            if (stats == null) return;
            bool entering = occupant != other.gameObject;
            occupant = other.gameObject;
            stats.Charge(chargePerSecond);
            SetBuffs(occupant, slowMultiplier, overdrive);
            if (entering) GameEvents.RaiseDockEngaged();
        }

        // Chỉ gỡ tác dụng trên đúng robot đang sạc và chỉ trả hệ số về 1 nếu robot đã rời các đế khác.
        void OnTriggerExit2D(Collider2D other)
        {
            if (other.gameObject != occupant) return;
            // Nếu hai đế chồng nhau, rời một đế vẫn có thể đang sạc trên đế còn lại.
            if (!StillOnAnotherDock(other.transform.position)) SetBuffs(occupant, 1f, 1f);
            occupant = null;
        }

        // Quét quanh tâm robot trong bán kính 0,1 và bỏ qua chính
        // đế vừa rời để xử lý trường hợp hai đế chồng nhau.
        bool StillOnAnotherDock(Vector2 playerPos)
        {
            var hits = Physics2D.OverlapCircleAll(playerPos, 0.1f, LayerMask.GetMask("Pickup"));
            foreach (var h in hits)
            {
                var dock = h.GetComponent<ChargingDock>();
                if (dock != null && dock != this) return true;
            }
            return false;
        }

        // Khi đế hết hạn ngay dưới chân robot, chủ động trả các
        // hệ số về 1 vì có thể không nhận được sự kiện rời đế.
        void ReleaseAndDespawn()
        {
            if (occupant != null) { SetBuffs(occupant, 1f, 1f); occupant = null; }
            if (Pool != null) Pool.Return(gameObject);
            else gameObject.SetActive(false);
        }

        // Thay hệ số tốc độ di chuyển và sức hút tạm thời. Truyền 1 cho cả hai tham số để về mức bình thường.
        static void SetBuffs(GameObject playerGo, float speedMultiplier, float overdrive)
        {
            var pc = playerGo.GetComponent<PlayerController>();
            if (pc != null) pc.SpeedMultiplier = speedMultiplier;
            var sw = playerGo.GetComponentInChildren<SuctionWeapon>();
            if (sw != null) sw.Overdrive = overdrive;
        }
    }
}
