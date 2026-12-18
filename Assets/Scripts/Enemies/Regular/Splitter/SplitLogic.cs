namespace VacuumSurvivor
{
    /// Cờ canSplit quyết định có tách con hay không. splitCount cho phép đổi số con mà không sửa hành vi.
    public static class SplitLogic
    {
        public static int ChildCount(bool canSplit, int splitCount) => canSplit ? splitCount : 0;
    }
}
