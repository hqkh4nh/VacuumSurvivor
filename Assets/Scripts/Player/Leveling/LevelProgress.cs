namespace VacuumSurvivor
{
    /// Giữ cấp hiện tại và số bụi dư sau khi lên cấp. Tổng lượng bụi cả lượt do RunTracker quản lý.
    public class LevelProgress
    {
        public int Level { get; private set; } = 1;
        public int Dust { get; private set; }
        public int DustForNext => LevelFormula.DustForLevel(Level);

        /// Trả về số cấp vừa tăng để UpgradeManager có thể xếp hàng nhiều lần chọn thẻ.
        public int AddDust(int amount)
        {
            Dust += amount;
            int gained = 0;
            // Trừ ngưỡng cũ trước khi tăng Level vì DustForNext tự tính lại theo cấp mới.
            while (Dust >= DustForNext)
            {
                Dust -= DustForNext;
                Level++;
                gained++;
            }
            return gained;
        }
    }
}
