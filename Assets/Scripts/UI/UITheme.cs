using UnityEngine;

namespace VacuumSurvivor
{
    // Bảng màu dùng chung của Canvas. Bốn số Color32 lần lượt là đỏ, lục, lam và độ đục từ 0 đến 255.
    internal static class UITheme
    {
        public static readonly Color Ink = new Color32(80, 54, 64, 255);  // Mực sẫm cho chữ trên nền sáng.
        public static readonly Color Cream = new Color32(255, 244, 226, 255);  // Chữ sáng trên nền đậm, màu lóe khi mất pin.
        public static readonly Color Teal = new Color32(33, 101, 93, 255);  // Màu tên phòng và tiêu đề chiến thắng.
        public static readonly Color Mint = new Color32(112, 216, 184, 255);  // Pin trên 60%.
        public static readonly Color Honey = new Color32(255, 195, 98, 255);  // Pin từ 30% đến 60% và thanh bụi.
        public static readonly Color Coral = new Color32(246, 112, 99, 255);  // Pin dưới 30%.
        public static readonly Color Warning = new Color32(164, 48, 54, 255);  // Chữ cảnh báo và tiêu đề thua.

        // percent là tỉ lệ từ 0 đến 1, ví dụ 0,6 nghĩa là 60%. BatteryColor.For dùng chung với đèn trên robot.
        // Hàm này đổi màu đèn sang bảng màu của HUD nên ngưỡng cảnh báo chỉ cần định nghĩa ở một nơi.
        public static Color Battery(float percent)
        {
            Color state = BatteryColor.For(percent);
            if (state == BatteryColor.Green) return Mint;
            return state == BatteryColor.Yellow ? Honey : Coral;
        }
    }
}
