namespace VacuumSurvivor
{
    /// <summary>Mỗi cấp cần thêm 4 bụi so với cấp trước. Từ cấp 1 lên 2 cần 5 + 1 × 4 = 9 bụi.</summary>
    public static class LevelFormula
    {
        // Cấp đầu là 1 nên cần 5 + 1 × 4 = 9 bụi. Mỗi cấp sau tăng yêu cầu thêm 4 đơn vị.
        public static int DustForLevel(int level) => 5 + level * 4;
    }
}
