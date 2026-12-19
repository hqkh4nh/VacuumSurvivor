using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>Đèn gắn trên thân robot, lấy tỉ lệ pin từ PlayerStats và màu từ BatteryColor.</summary>
    public class BatteryLED : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;  // Nguồn tỉ lệ pin hiện tại của robot.
        [SerializeField] SpriteRenderer led;  // Bộ vẽ riêng của đèn trên thân máy.
        [SerializeField] float blinkBelow = 0.3f;  // Dưới mốc này đèn báo pin yếu bằng cách nhấp nháy.
        [SerializeField] float blinkSpeed = 6f;  // Hệ số tăng tốc dao động độ đục theo thời gian thực.

        // Ưu tiên tham chiếu đã gán. Nếu thiếu, tìm PlayerStats ở cấp cha và tìm phần tử con tên LED.
        void Awake()
        {
            if (stats == null) stats = GetComponentInParent<PlayerStats>();
            if (led == null)
            {
                Transform t = transform.Find("LED");
                if (t != null) led = t.GetComponent<SpriteRenderer>();
            }
        }

        // Đổi màu theo tỉ lệ pin. Khi pin yếu, PingPong đưa hệ số
        // qua lại từ 0 đến 1 để độ đục dao động từ 30% đến 100%.
        void Update()
        {
            if (stats == null || led == null) return;
            float p = stats.Percent;
            Color c = BatteryColor.For(p);
            // Khi pin yếu, PingPong làm độ đục dao động từ 30% tới 100% theo thời gian thực.
            if (p < blinkBelow)
                c.a = Mathf.Lerp(0.3f, 1f, Mathf.PingPong(Time.unscaledTime * blinkSpeed, 1f));
            led.color = c;
        }
    }
}
