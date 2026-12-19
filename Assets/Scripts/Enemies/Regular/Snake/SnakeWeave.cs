using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Tính hướng bò của dây sạc mà không phụ thuộc Rigidbody2D,
    /// nên có thể kiểm tra riêng bằng SnakeWeaveTests.
    /// </summary>
    public static class SnakeWeave
    {
        // amp điều khiển độ lệch ngang, freq điều khiển tốc độ lượn.
        // Khi hai vị trí gần trùng nhau, dùng hướng phải làm trục tham chiếu thay cho vector gần bằng 0.
        public static Vector2 Direction(Vector2 toward, float time, float amp, float freq)
        {
            Vector2 forward = toward.sqrMagnitude > 0.0001f ? toward.normalized : Vector2.right;
            // Xoay vector tiến 90 độ thành hướng ngang.
            // Sin đổi dấu để uốn trái phải, chuẩn hóa lại để giữ tốc độ.
            Vector2 perp = new Vector2(-forward.y, forward.x);
            Vector2 dir = forward + perp * (amp * Mathf.Sin(freq * time));
            return dir.normalized;
        }
    }
}
