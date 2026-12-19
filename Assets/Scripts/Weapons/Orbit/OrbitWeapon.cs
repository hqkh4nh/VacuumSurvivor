using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Chổi quay quanh robot. Chỉ phần đầu của mỗi chổi kiểm tra quái để gây sát thương liên tục.
    /// </summary>
    public class OrbitWeapon : WeaponBase
    {
        [SerializeField] Transform pivot;  // Trục cha đặt ở tâm quay của cả bộ chổi.
        [SerializeField] Transform[] brooms;  // Các đầu chổi được bố trí quanh trục.
        [SerializeField] int[] count = { 1, 2, 3, 3, 4 };  // Số chổi cần bật theo từng cấp.
        [SerializeField] float[] dps = { 6f, 8f, 10f, 12f, 14f };  // Sát thương mỗi giây trên một chổi.
        [SerializeField] float[] radius = { 1.8f, 1.9f, 2.0f, 2.1f, 2.2f };  // Bán kính quỹ đạo từ tâm robot đến đầu chổi.
        [SerializeField] float[] rotSpeed = { 120f, 140f, 160f, 180f, 200f };  // Số độ trục quay được trong một giây.
        [SerializeField] float tipRadius = 0.4f;  // Bán kính kiểm tra trúng đòn quanh từng đầu chổi.

        // Pivot và Brooms cho phép công cụ dựng scene nối sẵn cây Transform.
        // Kind giúp WeaponManager tra đúng loại chổi.
        public Transform Pivot { get => pivot; set => pivot = value; }
        public Transform[] Brooms { get => brooms; set => brooms = value; }
        public override WeaponKind Kind => WeaponKind.Orbit;

        int enemyMask;  // Lớp nhận sát thương tại mỗi đầu chổi.
        float angle;  // Góc hiện tại quanh trục Z, tính bằng độ.

        // Ghi nhớ lớp Enemy trước khi quét trúng đòn.
        void Awake() => enemyMask = LayerMask.GetMask("Enemy");

        // Khi mới bật hoặc vừa lên cấp, tính lại số đầu chổi và khoảng cách giữa chúng.
        void OnEnable() => Layout();
        protected override void OnLevelChanged() => Layout();

        /// <summary>
        /// Chia đều 360 độ cho số chổi đang có. Ví dụ ba chổi lệch nhau 120 độ quanh cùng một trục.
        /// </summary>
        void Layout()
        {
            if (brooms == null) return;
            OrbitTuning t = OrbitStats.For(count, dps, radius, rotSpeed, Level);
            for (int i = 0; i < brooms.Length; i++)
            {
                if (brooms[i] == null) continue;
                bool on = i < t.Count;
                brooms[i].gameObject.SetActive(on);
                if (!on) continue;
                float a = (360f / t.Count) * i * Mathf.Deg2Rad;
                brooms[i].localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * t.Radius;
            }
        }

        // Nếu chưa sở hữu thì tắt cả trục.
        // Khi được phép đánh, quay trục cha rồi lấy vị trí thế giới của từng đầu để xét trúng đòn.
        void Update()
        {
            if (!CanFire)
            {
                if (pivot != null) pivot.gameObject.SetActive(false);
                return;
            }

            OrbitTuning t = OrbitStats.For(count, dps, radius, rotSpeed, Level);
            if (pivot != null)
            {
                if (!pivot.gameObject.activeSelf) { pivot.gameObject.SetActive(true); Layout(); }
                // Quay đối tượng cha để mọi chổi di chuyển đồng thời và vẫn cách đều nhau.
                angle += t.RotSpeed * Time.deltaTime;
                pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (brooms == null) return;
            // tipRadius là bán kính vùng gây sát thương của từng đầu chổi, còn Radius là bán kính quỹ đạo.
            float damage = t.Dps * Time.deltaTime;
            for (int i = 0; i < brooms.Length && i < t.Count; i++)
            {
                if (brooms[i] == null || !brooms[i].gameObject.activeSelf) continue;
                var hits = Physics2D.OverlapCircleAll(brooms[i].position, tipRadius, enemyMask);
                foreach (var h in hits)
                {
                    var target = h.GetComponent<IDamageable>();
                    if (target != null) target.TakeDamage(damage);
                }
            }
        }
    }
}
