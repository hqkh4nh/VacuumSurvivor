using UnityEngine;

namespace VacuumSurvivor
{
    // Bảng màu dùng chung của Canvas. Bốn số Color32 lần lượt là đỏ, lục, lam và độ đục từ 0 đến 255.
    internal static class UITheme
    {
        public static readonly Color Ink = new Color32(80, 54, 64, 255);
        public static readonly Color Cream = new Color32(255, 244, 226, 255);
        public static readonly Color Teal = new Color32(33, 101, 93, 255);
        public static readonly Color Mint = new Color32(112, 216, 184, 255);
        public static readonly Color Honey = new Color32(255, 195, 98, 255);
        public static readonly Color Coral = new Color32(246, 112, 99, 255);
        public static readonly Color Warning = new Color32(164, 48, 54, 255);

        // Dùng ngưỡng của đèn pin trên robot rồi đổi sang màu tương ứng của HUD để hai nơi báo cùng trạng thái.
        public static Color Battery(float percent)
        {
            Color state = BatteryColor.For(percent);
            if (state == BatteryColor.Green) return Mint;
            return state == BatteryColor.Yellow ? Honey : Coral;
        }
    }
}
