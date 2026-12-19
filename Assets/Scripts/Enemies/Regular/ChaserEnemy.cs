using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Quái đuổi thẳng về phía robot. Các loại cùng cách di chuyển có thể khác tốc độ và máu nhờ EnemyData.
    /// </summary>
    public class ChaserEnemy : EnemyBase
    {
        // Lấy hướng từ quái tới robot rồi chuẩn hóa để tốc độ đuổi chỉ phụ thuộc moveSpeed.
        // Mất mục tiêu thì dừng.
        protected override void Move()
        {
            if (player == null) { rb.linearVelocity = Vector2.zero; return; }
            Vector2 dir = ((Vector2)player.position - rb.position).normalized;
            rb.linearVelocity = dir * data.moveSpeed;
        }
    }
}
