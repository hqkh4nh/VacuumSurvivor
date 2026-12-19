using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Ghép các mẫu âm do ToneSynth tính thành AudioClip để Sfx phát.
    /// Mỗi hiệu ứng có tần số và thời lượng riêng.
    /// </summary>
    public static class SoundFactory
    {
        public const int Rate = 44100;  // Tần số lấy mẫu chung 44,1 kHz.

        // AudioClip có một kênh. Rate 44.100 nghĩa là mỗi giây có 44.100 mẫu âm thanh.
        public static AudioClip Clip(string name, float[] samples, int rate)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Ví dụ tiếng bắn dùng sóng vuông 640 Hz dài 0,09 giây, tương ứng 3.969 mẫu ở tần số lấy mẫu trên.
        public static AudioClip Shoot() =>
            Clip("sfx_shoot", ToneSynth.Tone(640f, 0.09f, Rate, ToneSynth.Wave.Square, 0.005f, 0.07f), Rate);
        // Tiếng nhặt bụi là sóng sin 1.040 Hz ngắn 0,06 giây vì có thể xảy ra nhiều lần liền nhau.
        public static AudioClip Pickup() =>
            Clip("sfx_pickup", ToneSynth.Tone(1040f, 0.06f, Rate, ToneSynth.Wave.Sine, 0.002f, 0.05f), Rate);
        // Dùng nhiễu ngắn cho va chạm. Với Wave.Noise, tần số tham gia tạo hạt giống cho chuỗi mẫu.
        public static AudioClip Hit() =>
            Clip("sfx_hit", ToneSynth.Tone(150f, 0.12f, Rate, ToneSynth.Wave.Noise, 0.002f, 0.11f), Rate);
        // Ba nốt tăng dần, mỗi nốt 0,08 giây nên cả đoạn lên cấp dài khoảng 0,24 giây.
        public static AudioClip LevelUp() =>
            Clip("sfx_levelup", ToneSynth.Arp(new[] { 523f, 659f, 784f }, 0.08f, Rate, ToneSynth.Wave.Square), Rate);
        // Ba nốt trầm đi xuống báo vào pha boss. Sóng vuông tạo âm sắc khác nhạc nền.
        public static AudioClip Boss() =>
            Clip("sfx_boss", ToneSynth.Arp(new[] { 196f, 165f, 131f }, 0.16f, Rate, ToneSynth.Wave.Square), Rate);
        // Ghép tiếng chuông và giai điệu thắng, chừa khoảng im lặng xấp xỉ 1/8 giây giữa hai đoạn.
        public static AudioClip Win()
        {
            var bell = ToneSynth.Arp(new[] { 1319f, 1568f, 1319f, 1568f }, 0.09f, Rate, ToneSynth.Wave.Sine);
            var jingle = ToneSynth.Arp(new[] { 523f, 659f, 784f, 1047f }, 0.12f, Rate, ToneSynth.Wave.Square);
            var samples = new float[bell.Length + Rate / 8 + jingle.Length];
            bell.CopyTo(samples, 0);
            jingle.CopyTo(samples, samples.Length - jingle.Length);
            return Clip("sfx_win", samples, Rate);
        }
        // Ba nốt đi xuống, mỗi nốt kéo dài 0,18 giây, dùng khi hết pin.
        public static AudioClip Lose() =>
            Clip("sfx_lose", ToneSynth.Arp(new[] { 330f, 247f, 196f }, 0.18f, Rate, ToneSynth.Wave.Square), Rate);
        // Hai nốt ngắn để phân biệt nhặt vật phẩm đặc biệt với một tiếng nhặt bụi.
        public static AudioClip PowerUp() =>
            Clip("sfx_powerup", ToneSynth.Arp(new[] { 784f, 1047f }, 0.07f, Rate, ToneSynth.Wave.Sine), Rate);
        // Cặp tần số 880 và 660 Hz luân phiên trong 0,3 giây để báo pin yếu.
        public static AudioClip LowBattery() =>
            Clip("sfx_low_battery", ToneSynth.Arp(new[] { 880f, 660f, 880f }, 0.1f, Rate, ToneSynth.Wave.Sine), Rate);
        // Ba nốt tăng dần báo robot vừa chạm được đế sạc.
        public static AudioClip DockEngaged() =>
            Clip("sfx_dock_engaged", ToneSynth.Arp(new[] { 392f, 523f, 659f }, 0.1f, Rate, ToneSynth.Wave.Sine), Rate);
        // Nhạc boss có tám nốt, mỗi nốt 0,18 giây. Sfx dùng AudioSource.loop để lặp cả đoạn.
        public static AudioClip BossMusicLoop() =>
            Clip("music_boss", ToneSynth.Arp(new[] { 147f, 220f, 147f, 196f, 139f, 208f, 139f, 175f },
                0.18f, Rate, ToneSynth.Wave.Sine), Rate);

        // Nhạc phòng dùng tám nốt, mỗi nốt 0,28 giây. RoomPitch của Sfx thay đổi tốc độ phát theo phòng.
        public static AudioClip MusicLoop()
        {
            float[] notes = { 220f, 262f, 330f, 262f, 294f, 349f, 294f, 220f };
            return Clip("music_loop", ToneSynth.Arp(notes, 0.28f, Rate, ToneSynth.Wave.Sine), Rate);
        }
    }
}
