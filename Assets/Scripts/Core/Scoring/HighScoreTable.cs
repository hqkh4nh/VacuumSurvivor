using System;
using System.Collections.Generic;
using System.Linq;

namespace VacuumSurvivor
{
    /// <summary>Một dòng kết quả có thể chuyển thành JSON để SaveSystem lưu trên máy.</summary>
    [Serializable]
    public struct HighScoreEntry
    {
        public int score;  // Tổng điểm dùng để so thứ hạng.
        public int seconds;  // Số giây thực chơi đã bỏ phần lẻ.
        public int level;  // Cấp của robot ở cuối ván.
        public string date;  // Ngày chơi được RunTracker ghi theo năm-tháng-ngày.
    }

    /// <summary>Tách quy tắc chọn 5 điểm cao nhất khỏi việc đọc ghi tệp để dễ kiểm thử.</summary>
    public static class HighScoreTable
    {
        public const int Capacity = 5;  // Giữ tối đa năm kết quả cao nhất.

        /// <summary>Sao chép danh sách trước khi thêm kết quả để giữ nguyên bảng đầu vào.</summary>
        public static List<HighScoreEntry> Insert(List<HighScoreEntry> table, HighScoreEntry entry)
        {
            // Tạo danh sách mới gồm các kết quả cũ và entry vừa kết thúc để giữ nguyên dữ liệu đầu vào.
            var combined = new List<HighScoreEntry>(table) { entry };
            // Sắp xếp ổn định giữ nguyên thứ tự khi bằng điểm, nên người có điểm trước đứng trên.
            return combined.OrderByDescending(e => e.score).Take(Capacity).ToList();
        }
    }
}
