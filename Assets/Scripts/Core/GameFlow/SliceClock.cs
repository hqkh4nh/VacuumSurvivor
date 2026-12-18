namespace VacuumSurvivor
{
    /// So sánh bằng &gt;= để vẫn gọi boss nếu một khung hình đi từ 179,99 lên 180,01 giây.
    public static class SliceClock
    {
        public static bool IsCleared(float elapsed, float duration) => elapsed >= duration;
    }
}
