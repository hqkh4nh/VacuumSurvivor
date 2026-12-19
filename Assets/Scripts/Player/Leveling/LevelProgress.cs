namespace VacuumSurvivor
{
    /// <summary>
    /// Giữ cấp hiện tại và số bụi dư sau khi lên cấp. Tổng lượng bụi cả lượt do RunTracker quản lý.
    /// </summary>
    public class LevelProgress
    {
        public int Level { get; private set; } = 1;  // Ván mới bắt đầu ở cấp 1.
        public int Dust { get; private set; }  // Bụi còn dư sau khi trừ chi phí lên cấp.
        public int DustForNext => LevelFormula.DustForLevel(Level);  // Tính lại ngưỡng theo Level sau mỗi lần tăng cấp.

        /// <summary>Trả về số cấp vừa tăng để UpgradeManager có thể xếp hàng nhiều lần chọn thẻ.</summary>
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
