using UnityEngine;

namespace VacuumSurvivor
{
    /// Quái đuổi thẳng về phía robot. Các loại cùng cách di chuyển có thể khác tốc độ và máu nhờ EnemyData.
    public class ChaserEnemy : EnemyBase
    {
        protected override void Move()
        {
            if (player == null) { rb.linearVelocity = Vector2.zero; return; }
            Vector2 dir = ((Vector2)player.position - rb.position).normalized;
            rb.linearVelocity = dir * data.moveSpeed;
        }
    }
}
