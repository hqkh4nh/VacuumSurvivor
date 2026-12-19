using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Tính các mẫu biên độ theo thời gian. SoundFactory chịu trách nhiệm đưa mảng kết quả vào AudioClip.
    /// </summary>
    public static class ToneSynth
    {
        // Sine tạo sóng sin êm, Square chuyển giữa hai mức âm, Noise cho biên độ ngẫu nhiên từng mẫu.
        public enum Wave { Sine, Square, Noise }

        /// <summary>
        /// freq là số chu kỳ sóng mỗi giây, rate là số mẫu mỗi giây.
        /// Attack tăng âm đầu nốt, decay giảm âm cuối nốt.
        /// </summary>
        public static float[] Tone(float freq, float seconds, int rate, Wave wave, float attack, float decay)
        {
            // n là số mẫu cần ghi. Ví dụ ở 44.100 mẫu mỗi giây, đoạn dài 0,1 giây cần 4.410 mẫu.
            int n = Mathf.RoundToInt(seconds * rate);
            if (n <= 0) return new float[0];

            // buf giữ biên độ của một kênh theo thứ tự thời gian. Chỉ số 0 là lúc bắt đầu phát.
            var buf = new float[n];
            // Cùng tần số và số mẫu cho cùng hạt giống ngẫu nhiên để có thể tái tạo tiếng nhiễu.
            var noise = new System.Random(unchecked(Mathf.RoundToInt(freq) * 7919 + n));
            // Đổi thời gian tăng và giảm âm từ giây sang số mẫu, giới hạn trong độ dài n của đoạn âm.
            int attackSamples = Mathf.Clamp(Mathf.RoundToInt(attack * rate), 0, n);
            int decaySamples = Mathf.Clamp(Mathf.RoundToInt(decay * rate), 0, n);

            for (int i = 0; i < n; i++)
            {
                // Mẫu thứ i nằm ở giây i/rate. Sóng vuông lấy dấu của sin để chuyển giữa hai mức biên độ.
                float t = (float)i / rate;
                float raw;
                switch (wave)
                {
                    case Wave.Square: raw = Mathf.Sin(2f * Mathf.PI * freq * t) >= 0f ? 1f : -1f; break;
                    case Wave.Noise: raw = (float)(noise.NextDouble() * 2.0 - 1.0); break;
                    default: raw = Mathf.Sin(2f * Mathf.PI * freq * t); break;
                }

                // env là hệ số âm lượng. Ở phần giữa nốt nó bằng 1,
                // còn hai đầu được giảm dần tùy khoảng cách tới mép.
                float env = 1f;
                // Tăng và giảm biên độ từ từ ở hai đầu để bớt tiếng tách khi phát.
                // Giữ mẫu cuối trong khoảng từ -1 đến 1.
                if (attackSamples > 0 && i < attackSamples) env = (float)i / attackSamples;
                // fromEnd đếm ngược về 0. Nếu hai vùng tăng và giảm âm chồng nhau thì chọn hệ số nhỏ hơn.
                int fromEnd = n - 1 - i;
                if (decaySamples > 0 && fromEnd < decaySamples) env = Mathf.Min(env, (float)fromEnd / decaySamples);

                buf[i] = Mathf.Clamp(raw * env, -1f, 1f);
            }
            return buf;
        }

        /// <summary>
        /// Nối lần lượt một nốt cho mỗi tần số. Tổng thời lượng phụ thuộc số nốt và noteSeconds.
        /// </summary>
        public static float[] Arp(float[] freqs, float noteSeconds, int rate, Wave wave)
        {
            if (freqs == null || freqs.Length == 0) return new float[0];
            var parts = new List<float>();
            // Mỗi nốt mở âm trong 0,01 giây và giảm âm ở nửa sau.
            // AddRange nối các đoạn mẫu theo thứ tự trong freqs.
            foreach (var f in freqs)
                parts.AddRange(Tone(f, noteSeconds, rate, wave, 0.01f, noteSeconds * 0.5f));
            return parts.ToArray();
        }
    }
}
