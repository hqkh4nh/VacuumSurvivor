using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>Dây sạc bò ngoằn ngoèo theo robot. Mỗi lần được bật lại đều tính nhịp uốn từ đầu.</summary>
    public class SnakeEnemy : EnemyBase
    {
        float startTime;  // Mốc tham chiếu để tính pha dao động từ lúc xuất hiện.

        // Mỗi lần lấy dây từ pool, đặt lại mốc để bắt đầu đường lượn từ đầu.
        protected override void OnEnable()
        {
            base.OnEnable();
            startTime = Time.time;
        }

        // toward là hướng thẳng tới robot.
        // SnakeWeave thêm độ lệch ngang theo tuổi của quái trước khi nhân tốc độ.
        protected override void Move()
        {
            if (player == null) { rb.linearVelocity = Vector2.zero; return; }
            Vector2 toward = (Vector2)player.position - rb.position;
            Vector2 dir = SnakeWeave.Direction(toward, Time.time - startTime, data.weaveAmp, data.weaveFreq);
            rb.linearVelocity = dir * data.moveSpeed;
        }

        // EnemyBase đã xét sát thương.
        // Phần riêng của dây là gọi Root để khóa di chuyển trong rootDuration giây.
        protected override void OnContactPlayer(PlayerStats stats)
        {
            var pc = stats.GetComponent<PlayerController>();
            if (pc != null) pc.Root(data.rootDuration);
        }
    }
}
