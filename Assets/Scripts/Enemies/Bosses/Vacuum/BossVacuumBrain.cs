namespace VacuumSurvivor
{
    /// <summary>
    /// Chu kỳ boss máy hút bụi gồm hút, nghỉ, thổi, nghỉ, báo hướng, lao rồi nghỉ.
    /// BossVacuum thực hiện từng hành động.
    /// </summary>
    public class BossVacuumBrain
    {
        public enum Phase { Suck, RestAfterSuck, Blow, RestAfterBlow, DashTelegraph, Dash, RestAfterDash }

        internal const float DefaultRestDuration = 1.5f;  // Thời gian của mỗi lần nghỉ giữa các chiêu, tính bằng giây.
        internal const float DefaultTelegraphDuration = 1f;  // Khoảng chờ từ lúc khóa hướng tới lúc lao.

        // Một quyết định ứng với một bước vật lý. Pulling kéo robot, BlowBurst tạo quái một lần,
        // DashTelegraphing báo hướng và DashActive duy trì vận tốc lao.
        public struct Decision
        {
            public Phase Phase;
            public bool Pulling;
            public bool BlowBurst;
            public bool DashTelegraphing;
            public bool DashActive;
        }

        readonly float suckDuration;  // Số giây kéo robot liên tục.
        readonly float restDuration;  // Số giây nghỉ sau từng đòn.
        readonly float telegraphDuration;  // Thời lượng cảnh báo hướng lao.
        readonly float dashDuration;  // Số giây duy trì vận tốc lao.

        Phase phase = Phase.Suck;  // Đòn mở đầu là hút robot.
        float timer;  // Số giây tích lũy trong pha hiện tại.

        public Phase Current => phase;  // Cho lớp hiển thị lấy trạng thái khởi đầu.

        // Với cấu hình mặc định, một vòng gồm 3 giây hút,
        // ba lần nghỉ 1,5 giây, báo lao 1 giây, lao 0,6 giây và một nhịp thổi.
        public BossVacuumBrain(float suckDuration = 3f, float restDuration = DefaultRestDuration,
            float telegraphDuration = DefaultTelegraphDuration, float dashDuration = 0.6f)
        {
            this.suckDuration = suckDuration;
            this.restDuration = restDuration;
            this.telegraphDuration = telegraphDuration;
            this.dashDuration = dashDuration;
        }

        // Cộng dt của bước vật lý rồi xét đúng một pha. Quyết định trả về mô tả hành động áp dụng ở bước này.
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
