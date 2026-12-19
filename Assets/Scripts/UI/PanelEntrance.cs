using UnityEngine;

namespace VacuumSurvivor
{
    // Hiệu ứng mở bảng dùng thời gian thực nên vẫn chạy khi bảng nâng cấp hoặc kết quả đặt timeScale về 0.
    internal sealed class PanelEntrance : MonoBehaviour
    {
        CanvasGroup group;  // Thay đổi độ đục của cả bảng và các phần tử con cùng lúc.
        Vector3 restScale;  // Tỉ lệ cần trả về khi hiệu ứng kết thúc hoặc bị ngắt.
        float elapsed;  // Số giây thực đã trôi qua từ lần Play gần nhất.
        float duration;  // Tổng thời gian chạy hiệu ứng, mặc định 0,2 giây khi gọi Play.

        // Tận dụng component có sẵn khi mở lại cùng một bảng và bắt đầu lại hiệu ứng từ đầu.
        public static void Play(GameObject panel, float seconds = 0.2f)
        {
            if (!Application.isPlaying) return;
            // AddComponent gọi Awake khi bảng đang hoạt động.
            // Nếu bảng đã có hiệu ứng thì dùng lại component cũ.
            var entrance = panel.GetComponent<PanelEntrance>();
            if (entrance == null) entrance = panel.AddComponent<PanelEntrance>();
            // Trả bảng về kích thước gốc trước khi ghi mốc mới để việc mở liên tiếp không làm bảng nhỏ dần.
            entrance.Restore();
            entrance.restScale = panel.transform.localScale;
            entrance.elapsed = 0f;
            entrance.duration = seconds;
            entrance.enabled = true;
            entrance.Apply(0f);
        }

        // CanvasGroup này điều khiển độ đục riêng cho hiệu ứng xuất hiện của bảng.
        void Awake()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            restScale = transform.localScale;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            // Chia thời gian đã chạy cho tổng thời gian để được tiến độ.
            // Clamp01 chặn giá trị vượt 1 ở khung cuối.
            float progress = Mathf.Clamp01(elapsed / duration);
            // Với hàm 1 − (1 − t)³, khi đi được nửa thời gian thì hiệu ứng đã đạt 87,5%, sau đó chậm dần.
            Apply(1f - Mathf.Pow(1f - progress, 3f));
            // Tắt riêng component này để ngừng Update. Bảng vẫn hiển thị và OnDisable chốt trạng thái cuối.
            if (progress >= 1f) enabled = false;
        }

        // progress đã qua hàm làm mượt.
        // Ở mốc 0 bảng có độ đục 45% và kích thước 96,5%. Ở mốc 1 cả hai đạt 100%.
        void Apply(float progress)
        {
            group.alpha = Mathf.Lerp(0.45f, 1f, progress);
            transform.localScale = restScale * Mathf.Lerp(0.965f, 1f, progress);
        }

        void OnDisable() => Restore();

        // Khôi phục độ đục và tỉ lệ gốc kể cả khi bảng bị đóng giữa hiệu ứng.
        void Restore()
        {
            if (group == null) return;
            group.alpha = 1f;
            transform.localScale = restScale;
        }
    }
}
