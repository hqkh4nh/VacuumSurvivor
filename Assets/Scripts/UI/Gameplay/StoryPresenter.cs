using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Xếp lời thoại ngắn của robot vào hàng đợi riêng để không chiếm chỗ cảnh báo trên HUD.
    public sealed class StoryPresenter : MonoBehaviour
    {
        [SerializeField] CanvasGroup bubble;
        [SerializeField] Text caption;

        static readonly string[] Arrival =
        {
            "Khoan… cục bụi kia vừa chạy à?",
            "Nhẹ thôi, chủ đang ngủ.",
            "Ai ăn bánh mà rơi đầy ra thế này?"
        };

        static readonly string[] Boss =
        {
            "Mèo ơi, giờ này còn chưa ngủ à?",
            "Lại con mèo ấy. Nó theo mình vào tận đây à?",
            "Ủa, cái máy cũ còn chạy được à?"
        };

        readonly Queue<string> pending = new Queue<string>();
        bool foundDust, lowBattery, charged;
        int room;
        float remaining;

        void OnEnable()
        {
            bubble.alpha = 0;
            GameEvents.LevelChanged += EnterRoom;
            GameEvents.BossPhase += MeetBoss;
            GameEvents.DustCollected += Collect;
            GameEvents.BatteryChanged += CheckBattery;
            GameEvents.DockEngaged += Charge;
            GameEvents.Won += Clear;
            GameEvents.Lost += Clear;
        }

        void OnDisable()
        {
            GameEvents.LevelChanged -= EnterRoom;
            GameEvents.BossPhase -= MeetBoss;
            GameEvents.DustCollected -= Collect;
            GameEvents.BatteryChanged -= CheckBattery;
            GameEvents.DockEngaged -= Charge;
            GameEvents.Won -= Clear;
            GameEvents.Lost -= Clear;
        }

        void Clear()
        {
            pending.Clear();
            remaining = 0;
            bubble.alpha = 0;
        }

        void EnterRoom(int index, string name)
        {
            Clear();
            room = index;
            if (room < Arrival.Length) pending.Enqueue(Arrival[room]);
        }

        void MeetBoss()
        {
            Clear();
            if (room < Boss.Length) pending.Enqueue(Boss[room]);
        }

        // Các cờ đánh dấu lần nhặt bụi, pin yếu và sạc đầu tiên giúp tránh lặp lời thoại ở mỗi sự kiện.
        void Collect(int amount)
        {
            if (foundDust || amount <= 0) return;
            foundDust = true;
            pending.Enqueue("Đứng yên cho mình hút coi!");
        }

        void CheckBattery(float value, float max)
        {
            if (lowBattery || value <= 0 || value >= max * 0.3f) return;
            lowBattery = true;
            pending.Enqueue("Chết rồi, ụ sạc đâu nhỉ?");
        }

        void Charge()
        {
            if (charged) return;
            charged = true;
            pending.Enqueue("Phù… đỡ rồi.");
        }

        // Ẩn lời thoại khi game dừng. Khi chơi tiếp, đọc lần lượt và giảm độ đục trong 0,35 giây cuối.
        void Update()
        {
            var game = GameManager.Instance;
            if (game == null || game.Current != GameManager.State.Playing || Time.timeScale == 0)
            {
                bubble.alpha = 0;
                return;
            }
            if (remaining <= 0)
            {
                if (pending.Count == 0) return;
                caption.text = pending.Dequeue();
                remaining = 3f;
            }
            remaining -= Time.deltaTime;
            bubble.alpha = Mathf.Clamp01(remaining / 0.35f);
        }
    }
}
