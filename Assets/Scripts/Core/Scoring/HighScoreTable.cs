using System;
using System.Collections.Generic;
using System.Linq;

namespace VacuumSurvivor
{
    /// Một dòng kết quả có thể chuyển thành JSON để SaveSystem lưu trên máy.
    [Serializable]
    public struct HighScoreEntry
    {
        public int score;
        public int seconds;
        public int level;
        public string date;
    }

    /// Tách quy tắc chọn 5 điểm cao nhất khỏi việc đọc ghi tệp để dễ kiểm thử.
    public static class HighScoreTable
    {
        public const int Capacity = 5;

        /// Sao chép danh sách trước khi thêm kết quả để giữ nguyên bảng đầu vào.
        public static List<HighScoreEntry> Insert(List<HighScoreEntry> table, HighScoreEntry entry)
        {
            var combined = new List<HighScoreEntry>(table) { entry };
            // Sắp xếp ổn định giữ nguyên thứ tự khi bằng điểm, nên người có điểm trước đứng trên.
            return combined.OrderByDescending(e => e.score).Take(Capacity).ToList();
        }
    }
}
