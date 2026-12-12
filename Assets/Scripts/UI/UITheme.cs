using UnityEngine;

namespace VacuumSurvivor
{
    internal static class UITheme
    {
        public static readonly Color Ink = new Color32(80, 54, 64, 255);
        public static readonly Color Cream = new Color32(255, 244, 226, 255);
        public static readonly Color Teal = new Color32(33, 101, 93, 255);
        public static readonly Color Mint = new Color32(112, 216, 184, 255);
        public static readonly Color Honey = new Color32(255, 195, 98, 255);
        public static readonly Color Coral = new Color32(246, 112, 99, 255);
        public static readonly Color Warning = new Color32(164, 48, 54, 255);

        public static Color Battery(float percent)
        {
            Color state = BatteryColor.For(percent);
            if (state == BatteryColor.Green) return Mint;
            return state == BatteryColor.Yellow ? Honey : Coral;
        }
    }
}
