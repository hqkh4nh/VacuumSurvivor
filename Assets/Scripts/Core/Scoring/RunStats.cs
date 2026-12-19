namespace VacuumSurvivor
{
    /// <summary>Lưu số liệu khi kết thúc một lượt để màn kết quả và bảng điểm dùng cùng dữ liệu.</summary>
    public struct RunStats
    {
        public int dust;  // Tổng số đơn vị bụi nhặt được, kể cả phần đã tiêu khi lên cấp.
        public int kills;  // Số địch đã hạ trong toàn bộ ván.
        public int seconds;  // Tổng số giây chơi qua tất cả phòng, đã bỏ phần lẻ.

        /// <summary>
        /// Mỗi đơn vị bụi được 10 điểm, mỗi quái 5 điểm, mỗi giây 2 điểm. Thắng cộng thêm 5.000.
        /// </summary>
        public int Score(bool won) => dust * 10 + kills * 5 + seconds * 2 + (won ? 5000 : 0);
    }
}
