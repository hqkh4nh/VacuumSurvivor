namespace VacuumSurvivor
{
    /// <summary>So sánh bằng &gt;= để vẫn gọi boss nếu một khung hình đi từ 179,99 lên 180,01 giây.</summary>
    public static class SliceClock
    {
        // elapsed và duration cùng đơn vị giây. Dùng >= để cả khung vượt qua mốc cũng được tính là đã đủ giờ.
        public static bool IsCleared(float elapsed, float duration) => elapsed >= duration;
    }
}
