namespace VacuumSurvivor
{
    /// <summary>Bộ đếm ba giai đoạn của Tất lẻ. Ngắm → lao → hồi sức, sau đó lặp lại.</summary>
    public class DashCycle
    {
        public enum Phase { Aiming, Dashing, Recovering }

        // Kết quả trả về cho một nhịp. Phase xác định có di chuyển không,
        // StartedDash để khóa hướng đúng một lần, Telegraphing dùng để đổi màu báo trước.
        public struct Decision
        {
            public Phase Phase;
            public bool StartedDash;
            public bool Telegraphing;
        }

        readonly float aimTime;  // Số giây đứng ngắm.
        readonly float dashDuration;  // Số giây lao theo hướng đã khóa.
        readonly float recoverTime;  // Số giây chờ sau khi lao.
        float timer;  // Thời gian tích lũy trong pha đang xử lý.

        public Phase Current { get; private set; } = Phase.Aiming;  // Chu kỳ bắt đầu ở bước ngắm để người chơi có thời gian né.

        // Nhận ba thời lượng từ EnemyData. Nếu không truyền thì lần lượt là 1, 0,5 và 0,6 giây.
        public DashCycle(float aimTime = 1f, float dashDuration = 0.5f, float recoverTime = 0.6f)
        {
            this.aimTime = aimTime;
            this.dashDuration = dashDuration;
            this.recoverTime = recoverTime;
        }

        // Trừ thời lượng vừa qua để giữ phần thời gian dư. StartedDash chỉ bật đúng nhịp chuyển sang lao.
        public Decision Tick(float dt)
        {
            timer += dt;
            bool started = false;

            switch (Current)
            {
                case Phase.Aiming:
                    if (timer >= aimTime) { Current = Phase.Dashing; timer -= aimTime; started = true; }
                    break;
                case Phase.Dashing:
                    if (timer >= dashDuration) { Current = Phase.Recovering; timer -= dashDuration; }
                    break;
                case Phase.Recovering:
                    if (timer >= recoverTime) { Current = Phase.Aiming; timer -= recoverTime; }
                    break;
            }

            return new Decision
            {
                Phase = Current,
                StartedDash = started,
                Telegraphing = Current == Phase.Aiming,
            };
        }
    }
}
