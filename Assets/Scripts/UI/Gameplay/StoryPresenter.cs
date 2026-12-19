using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>Xếp lời thoại ngắn của robot vào hàng đợi riêng để không chiếm chỗ cảnh báo trên HUD.</summary>
    public sealed class StoryPresenter : MonoBehaviour
    {
        [SerializeField] CanvasGroup bubble;  // Nhóm UI dùng chung cho nền và chữ, điều khiển bằng alpha.
        [SerializeField] Text caption;  // Nhãn hiển thị một câu tại một thời điểm.

        // Lời thoại khi vào từng phòng. Chỉ số khớp thứ tự trong GameManager.levels.
        static readonly string[] Arrival =
        {
            "Khoan… cục bụi kia vừa chạy à?",
            "Nhẹ thôi, chủ đang ngủ.",
            "Ai ăn bánh mà rơi đầy ra thế này?"
        };

        // Lời thoại riêng cho pha boss của cùng phòng, dùng chung chỉ số với Arrival.
        static readonly string[] Boss =
        {
            "Mèo ơi, giờ này còn chưa ngủ à?",
            "Lại con mèo ấy. Nó theo mình vào tận đây à?",
            "Ủa, cái máy cũ còn chạy được à?"
        };

        readonly Queue<string> pending = new Queue<string>();  // Xếp hàng để các câu đến cùng lúc không ghi đè lên nhau.
        // Ba cờ đánh dấu đã nhắc về nhặt bụi, pin yếu và sạc lần đầu trong vòng đời đối tượng.
        bool foundDust, lowBattery, charged;
        int room;  // Chỉ số chọn câu dành cho đúng phòng hiện tại.
        float remaining;  // Số giây còn hiển thị câu đang đọc.

        // Bắt đầu với khung thoại trong suốt và nối mỗi kiểu sự kiện với một hàm riêng.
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

        // Gỡ toàn bộ đăng ký ở OnEnable khi chuyển scene hoặc tắt thành phần này.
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

        // Xóa cả câu đang đọc lẫn các câu chờ để không hiện lại nội dung cũ.
        void Clear()
        {
            pending.Clear();
            remaining = 0;
            bubble.alpha = 0;
        }

        // Ghi lại chỉ số mới rồi xếp câu mở đầu nếu có dữ liệu ứng với phòng.
        void EnterRoom(int index, string name)
        {
            Clear();
            room = index;
            if (room < Arrival.Length) pending.Enqueue(Arrival[room]);
        }

        // Khi boss xuất hiện, ưu tiên câu giới thiệu của boss sau khi dọn lời thoại cũ.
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

        // Chỉ nhắc pin yếu lần đầu khi còn pin nhưng đã xuống dưới 30%.
        void CheckBattery(float value, float max)
        {
            if (lowBattery || value <= 0 || value >= max * 0.3f) return;
            lowBattery = true;
            pending.Enqueue("Chết rồi, ụ sạc đâu nhỉ?");
        }

        // Đánh dấu đã nhắc để lần sau bước vào đế sạc không lặp lại cùng câu.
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
                remaining = 3f;  // Hiện trong ba giây chơi. Độ đục giảm trong 0,35 giây cuối.
            }
            remaining -= Time.deltaTime;
            bubble.alpha = Mathf.Clamp01(remaining / 0.35f);
        }
    }
}
