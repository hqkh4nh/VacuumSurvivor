using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Nghe GameEvents để phát âm thanh. Tạo sẵn các AudioClip trong Awake, dùng nguồn riêng cho nhạc nền và hiệu ứng.
    public class Sfx : MonoBehaviour
    {
        const float MinGap = 0.05f;
        static readonly float[] RoomPitch = { 1f, 1.08f, 0.94f };

        AudioSource sfx;
        AudioSource music;
        AudioClip shoot, pickup, hit, levelUp, boss, win, lose, powerUp;
        AudioClip lowBattery, dockEngaged, roomMusic, bossMusic;
        bool lowBatteryWarned;
        readonly Dictionary<AudioClip, float> nextAllowed = new Dictionary<AudioClip, float>();

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.volume = 0.5f;

            music = gameObject.AddComponent<AudioSource>();
            roomMusic = SoundFactory.MusicLoop();
            bossMusic = SoundFactory.BossMusicLoop();
            music.clip = roomMusic;
            music.loop = true;
            music.volume = 0.25f;
            music.playOnAwake = false;

            shoot = SoundFactory.Shoot();
            pickup = SoundFactory.Pickup();
            hit = SoundFactory.Hit();
            levelUp = SoundFactory.LevelUp();
            boss = SoundFactory.Boss();
            win = SoundFactory.Win();
            lose = SoundFactory.Lose();
            powerUp = SoundFactory.PowerUp();
            lowBattery = SoundFactory.LowBattery();
            dockEngaged = SoundFactory.DockEngaged();
        }

        void Start() => music.Play();

        // Đăng ký theo vòng đời của component để khi đổi scene, nguồn âm cũ không còn nhận sự kiện.
        void OnEnable()
        {
            GameEvents.DustCollected += OnDust;
            GameEvents.BatteryChanged += OnBattery;
            GameEvents.DockEngaged += OnDockEngaged;
            GameEvents.PlayerLevelChanged += OnLevel;
            GameEvents.PlayerHurt += OnHurt;
            GameEvents.Shot += OnShot;
            GameEvents.PowerUpCollected += OnPowerUp;
            GameEvents.BossPhase += OnBoss;
            GameEvents.Won += OnWon;
            GameEvents.Lost += OnLost;
            GameEvents.LevelChanged += OnRoom;
        }

        void OnDisable()
        {
            GameEvents.DustCollected -= OnDust;
            GameEvents.BatteryChanged -= OnBattery;
            GameEvents.DockEngaged -= OnDockEngaged;
            GameEvents.PlayerLevelChanged -= OnLevel;
            GameEvents.PlayerHurt -= OnHurt;
            GameEvents.Shot -= OnShot;
            GameEvents.PowerUpCollected -= OnPowerUp;
            GameEvents.BossPhase -= OnBoss;
            GameEvents.Won -= OnWon;
            GameEvents.Lost -= OnLost;
            GameEvents.LevelChanged -= OnRoom;
        }

        // Mỗi clip có mốc phát lại riêng. Chặn các tiếng nhặt bụi cách nhau dưới 0,05 giây nhưng vẫn cho tiếng bắn phát cùng lúc.
        void Play(AudioClip clip)
        {
            if (clip == null || sfx == null) return;
            if (nextAllowed.TryGetValue(clip, out float t) && Time.unscaledTime < t) return;
            nextAllowed[clip] = Time.unscaledTime + MinGap;
            sfx.PlayOneShot(clip);
        }

        void OnDust(int amount) => Play(pickup);
        void OnDockEngaged() => Play(dockEngaged);
        void OnBattery(float current, float max)
        {
            if (max <= 0f || current <= 0f) return;
            float fraction = current / max;
            // Cảnh báo dưới 30% và chỉ cho phép cảnh báo lại sau khi pin hồi tới 35%, tránh lặp khi pin dao động quanh 30%.
            if (fraction >= 0.35f) lowBatteryWarned = false;
            if (fraction >= 0.3f || lowBatteryWarned) return;
            lowBatteryWarned = true;
            Play(lowBattery);
        }
        void OnLevel(int level) => Play(levelUp);
        void OnHurt() => Play(hit);
        void OnShot() => Play(shoot);
        void OnPowerUp(PowerUpKind kind) => Play(powerUp);
        // Khi chuyển sang đánh boss, thay bản nhạc nền. Thắng hoặc thua sẽ dừng nhạc và phát âm kết quả.
        void OnBoss()
        {
            Play(boss);
            music.pitch = 1f;
            music.clip = bossMusic;
            music.Play();
        }

        void OnWon()
        {
            music.Stop();
            Play(win);
        }

        void OnLost()
        {
            music.Stop();
            Play(lose);
        }

        // Đổi cao độ theo phòng và chỉ khởi động lại nhạc phòng nếu trước đó đang dùng bản khác.
        void OnRoom(int index, string name)
        {
            music.pitch = RoomPitch[Mathf.Clamp(index, 0, RoomPitch.Length - 1)];
            if (music.clip == roomMusic) return;
            music.clip = roomMusic;
            music.Play();
        }
    }
}
