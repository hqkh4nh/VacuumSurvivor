using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Lưu bảng xếp hạng dạng JSON trong thư mục dữ liệu của ứng dụng trên từng thiết bị.
    public static class SaveSystem
    {
        // Bọc danh sách vào một đối tượng có trường entries để JsonUtility đọc và ghi.
        [System.Serializable]
        class Board { public List<HighScoreEntry> entries = new List<HighScoreEntry>(); }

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
