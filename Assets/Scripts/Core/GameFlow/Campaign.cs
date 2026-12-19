namespace VacuumSurvivor
{
    /// <summary>
    /// Lớp C# độc lập lưu tiến độ qua các phòng. Có thể kiểm tra bằng CampaignTests mà không cần tải scene.
    /// </summary>
    public class Campaign
    {
        readonly int levelCount;  // Tổng số phòng đã cấu hình, giữ nguyên trong suốt ván.

        // Chỉ số bắt đầu từ 0 nên phòng cuối của chiến dịch 3 phòng có Index bằng 2.
        public int Index { get; private set; }

        // Khi dữ liệu đầu vào nhỏ hơn 1, vẫn coi như có một phòng để chỉ số 0 là hợp lệ.
        public Campaign(int levelCount)
        {
            this.levelCount = levelCount < 1 ? 1 : levelCount;
        }

        public bool IsFinalLevel => Index >= levelCount - 1;  // Index bắt đầu ở 0 nên phòng cuối có chỉ số levelCount − 1.

        /// <summary>
        /// true nghĩa là đã sang phòng kế tiếp. false nghĩa là vừa hạ boss cuối, GameManager sẽ gọi Win.
        /// </summary>
        public bool BossDefeated()
        {
            if (IsFinalLevel) return false;
            Index++;
            return true;
        }
    }
}
