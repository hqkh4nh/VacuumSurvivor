namespace VacuumSurvivor
{
    /// <summary>
    /// Cờ canSplit quyết định có tách con hay không. splitCount cho phép đổi số con mà không sửa hành vi.
    /// </summary>
    public static class SplitLogic
    {
        // Chỉ trả về số con yêu cầu nếu prefab còn được phép tách. Nếu không, vòng lặp sinh con sẽ chạy 0 lần.
        public static int ChildCount(bool canSplit, int splitCount) => canSplit ? splitCount : 0;
    }
}
