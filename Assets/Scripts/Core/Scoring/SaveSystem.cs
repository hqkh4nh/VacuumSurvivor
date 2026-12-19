using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>Lưu bảng xếp hạng dạng JSON trong thư mục dữ liệu của ứng dụng trên từng thiết bị.</summary>
    public static class SaveSystem
    {
        // Bọc danh sách vào một đối tượng có trường entries để JsonUtility đọc và ghi.
        [System.Serializable]
        class Board { public List<HighScoreEntry> entries = new List<HighScoreEntry>(); }

        // Đường dẫn ghi được trên máy người chơi.
        // Dữ liệu bảng điểm được lưu riêng với PlayerPrefs của âm lượng.
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "highscores.json");

        // Lần chơi đầu hoặc tệp không đọc được đều cho bảng rỗng để menu vẫn mở được.
        public static List<HighScoreEntry> Load()
        {
            try
            {
                if (!File.Exists(Path)) return new List<HighScoreEntry>();
                var board = JsonUtility.FromJson<Board>(File.ReadAllText(Path));
                return board?.entries ?? new List<HighScoreEntry>();
            }
            catch
            {
                return new List<HighScoreEntry>();
            }
        }

        // Bọc danh sách vào Board để JsonUtility có đối tượng gốc rồi ghi toàn bộ bảng mới.
        // Nếu ghi thất bại, báo qua Console để ván chơi vẫn có thể kết thúc.
        public static void Save(List<HighScoreEntry> entries)
        {
            try
            {
                File.WriteAllText(Path, JsonUtility.ToJson(new Board { entries = entries }));
            }
            catch (IOException e)
            {
                Debug.LogWarning("Could not save high scores: " + e.Message);
            }
        }
    }
}
