namespace VacuumSurvivor
{
    /// Lưu số liệu khi kết thúc một lượt để màn kết quả và bảng điểm dùng cùng dữ liệu.
    public struct RunStats
    {
        public int dust;
        public int kills;
        public int seconds;

        /// Mỗi đơn vị bụi được 10 điểm, mỗi quái 5 điểm, mỗi giây 2 điểm. Thắng cộng thêm 5.000.
        public int Score(bool won) => dust * 10 + kills * 5 + seconds * 2 + (won ? 5000 : 0);
    }
}
