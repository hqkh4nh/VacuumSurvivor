using UnityEngine;

namespace VacuumSurvivor
{
    // Hiệu ứng mở bảng dùng thời gian thực nên vẫn chạy khi bảng nâng cấp hoặc kết quả đặt timeScale về 0.
    internal sealed class PanelEntrance : MonoBehaviour
    {
        CanvasGroup group;
        Vector3 restScale;
        float elapsed;
        float duration;

        // Tận dụng component có sẵn khi mở lại cùng một bảng và bắt đầu lại hiệu ứng từ đầu.
        public static void Play(GameObject panel, float seconds = 0.2f)
        {
            if (!Application.isPlaying) return;
            var entrance = panel.GetComponent<PanelEntrance>();
            if (entrance == null) entrance = panel.AddComponent<PanelEntrance>();
            entrance.Restore();
            entrance.restScale = panel.transform.localScale;
            entrance.elapsed = 0f;
            entrance.duration = seconds;
            entrance.enabled = true;
            entrance.Apply(0f);
        }

        void Awake()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            restScale = transform.localScale;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            // Hàm bậc ba làm bảng hiện nhanh lúc đầu rồi chậm dần khi gần đạt kích thước gốc.
            Apply(1f - Mathf.Pow(1f - progress, 3f));
            if (progress >= 1f) enabled = false;
        }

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
