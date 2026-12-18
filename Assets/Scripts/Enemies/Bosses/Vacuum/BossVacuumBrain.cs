namespace VacuumSurvivor
{
    /// Chu kỳ boss máy hút bụi gồm hút, nghỉ, thổi, nghỉ, báo hướng, lao rồi nghỉ. BossVacuum thực hiện từng hành động.
    public class BossVacuumBrain
    {
        public enum Phase { Suck, RestAfterSuck, Blow, RestAfterBlow, DashTelegraph, Dash, RestAfterDash }

        internal const float DefaultRestDuration = 1.5f;
        internal const float DefaultTelegraphDuration = 1f;

        public struct Decision
        {
            public Phase Phase;
            public bool Pulling;
            public bool BlowBurst;
            public bool DashTelegraphing;
            public bool DashActive;
        }

        readonly float suckDuration;
        readonly float restDuration;
        readonly float telegraphDuration;
        readonly float dashDuration;

        Phase phase = Phase.Suck;
        float timer;

        public Phase Current => phase;

        // Với cấu hình mặc định, một vòng gồm 3 giây hút, ba lần nghỉ 1,5 giây, báo lao 1 giây, lao 0,6 giây và một nhịp thổi.
        public BossVacuumBrain(float suckDuration = 3f, float restDuration = DefaultRestDuration,
            float telegraphDuration = DefaultTelegraphDuration, float dashDuration = 0.6f)
        {
            this.suckDuration = suckDuration;
            this.restDuration = restDuration;
            this.telegraphDuration = telegraphDuration;
            this.dashDuration = dashDuration;
        }

        public Decision Tick(float dt)
        {
            timer += dt;
            // Ghi lại pha của nhịp hiện tại trước khi Advance chuẩn bị pha kế tiếp.
            var d = new Decision { Phase = phase };
            switch (phase)
            {
                case Phase.Suck:
                    d.Pulling = true;
                    if (timer >= suckDuration) Advance(Phase.RestAfterSuck);
                    break;
                case Phase.RestAfterSuck:
                    if (timer >= restDuration) Advance(Phase.Blow);
                    break;
                case Phase.Blow:
                    // Thổi chỉ diễn ra đúng một nhịp, tránh sinh cả vòng quái ở mỗi khung hình.
                    d.BlowBurst = true;
                    Advance(Phase.RestAfterBlow);
                    break;
                case Phase.RestAfterBlow:
                    if (timer >= restDuration) Advance(Phase.DashTelegraph);
                    break;
                case Phase.DashTelegraph:
                    d.DashTelegraphing = true;
                    if (timer >= telegraphDuration) Advance(Phase.Dash);
                    break;
                case Phase.Dash:
                    d.DashActive = true;
                    if (timer >= dashDuration) Advance(Phase.RestAfterDash);
                    break;
                case Phase.RestAfterDash:
                    if (timer >= restDuration) Advance(Phase.Suck);
                    break;
            }
            return d;
        }

        // Bộ đếm đo thời gian từ lúc vào từng pha nên cần đặt lại mỗi lần chuyển.
        void Advance(Phase next)
        {
            phase = next;
            timer = 0f;
        }
    }
}
