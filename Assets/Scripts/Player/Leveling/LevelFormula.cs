namespace VacuumSurvivor
{
    /// Mỗi cấp cần thêm 4 bụi so với cấp trước. Từ cấp 1 lên 2 cần 5 + 1 × 4 = 9 bụi.
    public static class LevelFormula
    {
        public static int DustForLevel(int level) => 5 + level * 4;
    }
}
