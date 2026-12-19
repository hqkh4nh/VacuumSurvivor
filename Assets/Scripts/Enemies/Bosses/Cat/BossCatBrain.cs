namespace VacuumSurvivor
{
    /// <summary>
    /// Quyết định lúc rụng tóc, báo đòn và tát.
    /// BossCat nhận kết quả từng nhịp để điều khiển hình ảnh và vật lý.
    /// </summary>
    public class BossCatBrain
    {
        // Hai trạng thái chính là đi quanh phòng và lấy đà.
        // Rụng tóc có bộ đếm riêng nên có thể diễn ra ở cả hai.
        public enum Phase { Roaming, SlapWindup }

        // Kết quả của một lần Tick. Shed yêu cầu sinh tóc, Telegraphing bật cảnh báo, SlapHit cho phép gây
        // sát thương. Enraged và SpeedMult mô tả trạng thái nổi giận cùng hệ số tốc độ.
        public struct Decision
        {
            public bool Shed;
            public bool Telegraphing;
            public bool SlapHit;
            public bool Enraged;
            public float SpeedMult;
        }

        readonly float shedInterval;  // Khoảng rụng tóc bình thường, tính bằng giây.
        readonly float enragedShedInterval;  // Khoảng rụng tóc khi máu thấp.
        readonly float slapCooldown;  // Thời gian cần tích lũy trước khi có thể báo cú tát.
        readonly float slapRange;  // Cự ly để bắt đầu báo và để đánh trúng.
        readonly float windup;  // Khoảng lấy đà cho robot né.
        readonly float enrageFraction;  // Ngưỡng tỉ lệ máu để nổi giận.
        readonly float enragedSpeedMult;  // Hệ số nhân tốc độ di chuyển khi nổi giận.

        float shedTimer;  // Thời gian từ lần rụng tóc gần nhất.
        float slapTimer;  // Thời gian chờ tát đã tích lũy khi đi quanh phòng.
        float windupTimer;  // Thời gian đã lấy đà ở cú hiện tại.

        public Phase Current { get; private set; } = Phase.Roaming;  // Khởi đầu bằng đi quanh phòng, chưa vung chân.

        // BossCat truyền các mốc theo prefab.
        // Nếu dùng hai tham số cuối mặc định, dưới 30% máu mèo chạy bằng 150% tốc độ ban đầu.
        public BossCatBrain(float shedInterval = 3f, float enragedShedInterval = 2f,
            float slapCooldown = 6f, float slapRange = 3f, float windup = 0.7f,
            float enrageFraction = 0.3f, float enragedSpeedMult = 1.5f)
        {
            this.shedInterval = shedInterval;
            this.enragedShedInterval = enragedShedInterval;
            this.slapCooldown = slapCooldown;
            this.slapRange = slapRange;
            this.windup = windup;
            this.enrageFraction = enrageFraction;
            this.enragedSpeedMult = enragedSpeedMult;
        }

        // hpFraction là tỉ lệ từ 0 đến 1. Dưới ngưỡng mặc định 0,3 mèo chạy nhanh hơn và đổi chu kỳ rụng tóc.
        public Decision Tick(float dt, float distToPlayer, float hpFraction)
        {
            var d = new Decision
            {
                Enraged = hpFraction < enrageFraction,
            };
            d.SpeedMult = d.Enraged ? enragedSpeedMult : 1f;

            float interval = d.Enraged ? enragedShedInterval : shedInterval;
            shedTimer += dt;
            if (shedTimer >= interval)
            {
                d.Shed = true;
                // Trừ một chu kỳ để giữ lại phần lẻ đã trôi qua thay vì làm chậm lần rụng kế tiếp.
                shedTimer -= interval;
            }

            if (Current == Phase.Roaming)
            {
                slapTimer += dt;
                // Khi robot ở xa, thời gian chờ vẫn tích lũy. Đã hồi xong thì vừa vào tầm sẽ bắt đầu báo đòn.
                if (slapTimer >= slapCooldown && distToPlayer <= slapRange)
                {
                    Current = Phase.SlapWindup;
                    windupTimer = 0f;
                    slapTimer = 0f;
                }
            }

            if (Current == Phase.SlapWindup)
            {
                d.Telegraphing = true;
                windupTimer += dt;
                if (windupTimer >= windup)
                {
                    // Kiểm tra khoảng cách lần nữa khi vung chân để
                    // robot kịp thoát khỏi tầm trong lúc báo đòn.
                    d.SlapHit = distToPlayer <= slapRange;
                    Current = Phase.Roaming;
                }
            }

            return d;
        }
    }
}
