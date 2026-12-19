namespace VacuumSurvivor
{
    /// <summary>
    /// Tách hai phép thử để kiểm tra được các mốc xác suất bằng dữ liệu cố định trong EditMode.
    /// </summary>
    public static class PowerUpRoll
    {
        // Giá trị bằng đúng xác suất rơi đã nằm ngoài khoảng được nhận vật phẩm.
        public static bool ShouldDrop(double roll01, float chance) => roll01 < chance;

        // Chia khoảng từ 0 đến dưới 1 thành ba phần bằng nhau cho pin, nam châm và bom.
        public static PowerUpKind Pick(double roll01)
        {
            if (roll01 < 1.0 / 3.0) return PowerUpKind.Battery;
            if (roll01 < 2.0 / 3.0) return PowerUpKind.Magnet;
            return PowerUpKind.Bomb;
        }
    }
}
