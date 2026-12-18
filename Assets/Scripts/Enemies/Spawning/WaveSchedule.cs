namespace VacuumSurvivor
{
    /// Lấy đợt có mốc bắt đầu gần nhất đã tới. Nếu chưa tới mốc nào thì lấy đợt sớm nhất.
    public static class WaveSchedule
    {
        public static WaveEntry Current(float t, WaveEntry[] entries)
        {
            if (entries == null || entries.Length == 0) return null;

            WaveEntry earliest = entries[0];
            WaveEntry best = null;
            // Duyệt cả mảng để kết quả vẫn đúng khi các mốc trong Inspector không xếp theo thời gian.
            foreach (var e in entries)
            {
                if (e.startTime < earliest.startTime) earliest = e;
                if (e.startTime <= t && (best == null || e.startTime > best.startTime)) best = e;
            }
            return best ?? earliest;
        }
    }
}
