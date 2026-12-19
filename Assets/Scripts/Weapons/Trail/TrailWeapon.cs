using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Theo chu kỳ, thả một TrailPatch tại vị trí robot. Từng vệt tự xử lý thời gian tồn tại và sát thương.
    /// </summary>
    public class TrailWeapon : WeaponBase
    {
        [SerializeField] GameObjectPool pool;  // Pool chứa các mảng nước có thể tái sử dụng.
        [SerializeField] float[] dps = { 5f, 7f, 9f, 10f, 12f };  // Sát thương liên tục theo giây của từng vệt.
        [SerializeField] float[] interval = { 0.6f, 0.55f, 0.5f, 0.45f, 0.4f };  // Khoảng thời gian giữa hai lần thả.
        [SerializeField] float[] lifetime = { 3f, 3.5f, 4f, 4.5f, 5f };  // Thời gian một vệt còn trên sàn.
        // Bán kính gây sát thương, gấp đôi để ra đường kính hình vẽ.
        [SerializeField] float[] width = { 0.4f, 0.48f, 0.55f, 0.63f, 0.7f };

        // Pool được gán lúc dựng robot. Mã Trail giúp thẻ nâng cấp chọn đúng vũ khí.
        public GameObjectPool Pool { get => pool; set => pool = value; }
        public override WeaponKind Kind => WeaponKind.Trail;

        float cooldownLeft;  // Số giây còn lại trước khi thả vệt mới.

        // Đếm thời gian theo game. Khi đủ thời gian thì lấy
        // một vệt tại vị trí robot, kể cả lúc robot đứng yên.
        void Update()
        {
            if (!CanFire || pool == null) return;

            cooldownLeft -= Time.deltaTime;
            if (cooldownLeft > 0f) return;

            // Interval quyết định lúc thả vệt tiếp theo. Lifetime quyết định vệt vừa thả ở trên sàn bao lâu.
            TrailTuning t = TrailStats.For(dps, interval, lifetime, width, Level);
            var go = pool.Get(transform.position);
            var patch = go.GetComponent<TrailPatch>();
            if (patch != null) patch.Init(t.Dps, t.Lifetime, t.Width, pool);
            cooldownLeft = t.Interval;
        }
    }
}
