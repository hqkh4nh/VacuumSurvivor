using UnityEngine;

namespace VacuumSurvivor
{
    /// Tất lẻ đứng yên báo trước rồi lao theo hướng đã khóa. Người chơi có thể né bằng cách đổi hướng sau đó.
    public class DasherEnemy : EnemyBase
    {
        [SerializeField] Color telegraphColor = new Color(0.95f, 0.85f, 0.3f);

        DashCycle cycle;
        Vector2 dashDir;
        bool wasTelegraphing;

        // Tạo lại chu kỳ khi lấy từ pool để con vừa xuất hiện luôn bắt đầu bằng ngắm.
        protected override void OnEnable()
        {
            base.OnEnable();
            cycle = new DashCycle(data.aimTime, data.dashDuration, data.recoverTime);
            dashDir = Vector2.zero;
            wasTelegraphing = false;
        }

        protected override void Move()
        {
            var d = cycle.Tick(Time.fixedDeltaTime);
            // Chỉ lấy hướng một lần. Nếu cập nhật liên tục trong lúc lao thì quái sẽ bẻ lái đuổi theo robot.
            if (d.StartedDash && player != null)
                dashDir = ((Vector2)player.position - rb.position).normalized;

            ApplyTelegraph(d.Telegraphing);
            rb.linearVelocity = d.Phase == DashCycle.Phase.Dashing ? dashDir * data.dashSpeed : Vector2.zero;
        }

        void ApplyTelegraph(bool telegraphing)
        {
            if (telegraphing) { sr.color = telegraphColor; wasTelegraphing = true; }
            else if (wasTelegraphing) { sr.color = data.bodyColor; wasTelegraphing = false; }
        }
    }
}
