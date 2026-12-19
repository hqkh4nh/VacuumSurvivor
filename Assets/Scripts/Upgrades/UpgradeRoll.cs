using System;
using System.Collections.Generic;

namespace VacuumSurvivor
{
    /// <summary>
    /// Lọc thẻ chưa đạt cấp tối đa rồi bốc ngẫu nhiên từ danh sách tạm để giữ nguyên danh mục gốc.
    /// </summary>
    public static class UpgradeRoll
    {
        // all là danh sách ứng viên, levelOf tra cấp hiện tại,
        // n là số thẻ cần rút và rng cung cấp chỉ số ngẫu nhiên.
        public static List<UpgradeData> Pick(IReadOnlyList<UpgradeData> all, Func<UpgradeData, int> levelOf, int n, Random rng)
        {
            var pool = new List<UpgradeData>();
            foreach (var u in all)
                if (levelOf(u) < u.maxLevel) pool.Add(u);

            var result = new List<UpgradeData>();
            // Xóa thẻ vừa chọn để không lặp. Nếu còn ít hơn n thẻ thì trả về tất cả số còn lại.
            while (result.Count < n && pool.Count > 0)
            {
                int i = rng.Next(pool.Count);
                result.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return result;
        }
    }
}
