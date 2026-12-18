using UnityEngine;

namespace VacuumSurvivor
{
    /// Quy ước màu theo tỉ lệ 0 đến 1. Đúng 30% và 60% đều màu vàng, dưới 30% đỏ và trên 60% xanh.
    public static class BatteryColor
    {
        public static readonly Color Green = new Color(0.290f, 0.871f, 0.502f);  // #4ADE80
        public static readonly Color Yellow = new Color(0.980f, 0.800f, 0.082f); // #FACC15
        public static readonly Color Red = new Color(0.937f, 0.267f, 0.267f);    // #EF4444

        public static Color For(float percent)
        {
            if (percent > 0.6f) return Green;
            if (percent >= 0.3f) return Yellow;
            return Red;
        }
    }
}
