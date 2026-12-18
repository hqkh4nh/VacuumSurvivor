namespace VacuumSurvivor
{
    /// Quyết định lúc rụng tóc, báo đòn và tát. BossCat nhận kết quả từng nhịp để điều khiển hình ảnh và vật lý.
    public class BossCatBrain
    {
        public enum Phase { Roaming, SlapWindup }

        public struct Decision
        {
            public bool Shed;
            public bool Telegraphing;
            public bool SlapHit;
            public bool Enraged;
            public float SpeedMult;
        }

        readonly float shedInterval;
        readonly float enragedShedInterval;
        readonly float slapCooldown;
        readonly float slapRange;
        readonly float windup;
        readonly float enrageFraction;
        readonly float enragedSpeedMult;

        float shedTimer;
        float slapTimer;
        float windupTimer;

        public Phase Current { get; private set; } = Phase.Roaming;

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
                    // Kiểm tra khoảng cách lần nữa khi vung chân để robot kịp thoát khỏi tầm trong lúc báo đòn.
                    d.SlapHit = distToPlayer <= slapRange;
                    Current = Phase.Roaming;
                }
            }

            return d;
        }
    }
}
