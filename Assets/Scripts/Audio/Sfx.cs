using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Nghe GameEvents để phát âm thanh.
    /// Tạo sẵn các AudioClip trong Awake, dùng nguồn riêng cho nhạc nền và hiệu ứng.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const float MinGap = 0.05f;  // Khoảng chờ giữa hai lần phát cùng âm thanh tính theo giây thực.
        static readonly float[] RoomPitch = { 1f, 1.08f, 0.94f };  // Hệ số cao độ lần lượt cho phòng khách, phòng ngủ, bếp.

        AudioSource sfx;  // Nguồn phát các tiếng ngắn bằng PlayOneShot.
        AudioSource music;  // Nguồn lặp nhạc nền, có thể đổi giữa nhạc phòng và nhạc boss.
        // Tạo mỗi clip hiệu ứng một lần. Các biến giữ tiếng bắn, nhặt bụi,
        // trúng đòn, lên cấp, gọi boss, kết quả ván và nhặt vật phẩm.
        AudioClip shoot, pickup, hit, levelUp, boss, win, lose, powerUp;
        // lowBattery và dockEngaged báo trạng thái pin. roomMusic và bossMusic là hai đoạn nhạc phát lặp.
        AudioClip lowBattery, dockEngaged, roomMusic, bossMusic;
        bool lowBatteryWarned;  // Đã báo pin yếu trong lần xuống pin này chưa.
        // Thời điểm sớm nhất được phát lại từng clip.
        readonly Dictionary<AudioClip, float> nextAllowed = new Dictionary<AudioClip, float>();

        // Tách nhạc ở mức 0,25 và hiệu ứng ở mức 0,5 để âm báo nghe rõ.
        // Thanh âm lượng trong Pause điều chỉnh chung qua AudioListener.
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

        // Bắt đầu phát khi cả hai nguồn đã được tạo và clip nhạc đã gán xong.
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

        // Gỡ đúng các hàm đã đăng ký để âm thanh của scene cũ không tiếp tục nhận thông báo.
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

        // Mỗi clip có mốc phát lại riêng.
        // Chặn các tiếng nhặt bụi cách nhau dưới 0,05 giây nhưng vẫn cho tiếng bắn phát cùng lúc.
        void Play(AudioClip clip)
        {
            if (clip == null || sfx == null) return;
            if (nextAllowed.TryGetValue(clip, out float t) && Time.unscaledTime < t) return;
            nextAllowed[clip] = Time.unscaledTime + MinGap;
            sfx.PlayOneShot(clip);
        }

        // Mỗi lần nhận sự kiện chỉ yêu cầu phát một tiếng, kể cả khi giá trị bụi amount lớn hơn 1.
        void OnDust(int amount) => Play(pickup);
        void OnDockEngaged() => Play(dockEngaged);
        // Đọc tỉ lệ current/max. Pin đã cạn dành cho âm báo thua,
        // còn max không hợp lệ thì bỏ qua để tránh chia cho 0.
        void OnBattery(float current, float max)
        {
            if (max <= 0f || current <= 0f) return;
            float fraction = current / max;
            // Cảnh báo dưới 30% và chỉ cho phép cảnh báo lại sau khi
            // pin hồi tới 35%, tránh lặp khi pin dao động quanh 30%.
            if (fraction >= 0.35f) lowBatteryWarned = false;
            if (fraction >= 0.3f || lowBatteryWarned) return;
            lowBatteryWarned = true;
            Play(lowBattery);
        }
        // Bốn sự kiện lên cấp, trúng đòn, bắn và nhặt vật phẩm đều
        // đi qua Play để dùng chung quy tắc giới hạn tần suất.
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

        // Khi thắng, dừng nhạc đang lặp trước khi phát đoạn chuông kết thúc.
        void OnWon()
        {
            music.Stop();
            Play(win);
        }

        // Khi thua, dừng nhạc và phát chuỗi nốt đi xuống.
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
