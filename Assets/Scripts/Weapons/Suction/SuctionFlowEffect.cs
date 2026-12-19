using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Vẽ luồng xoáy và vệt bụi chuyển động vào trong. Cả lực hút và kỹ năng E đều dùng được hiệu ứng này.
    /// </summary>
    public class SuctionFlowEffect : MonoBehaviour
    {
        const int FlowCount = 5;  // Số nhánh xoáy hướng về tâm.
        const int DustCount = 10;  // Số vệt ngắn mô phỏng bụi đang bay.
        const int Points = 18;  // Số đỉnh lấy mẫu dọc mỗi đường cong.
        LineRenderer[] flows;  // Các đường chính dùng lại cho từng khung.
        LineRenderer[] dust;  // Các vệt phụ chỉ cần hai đầu mút.
        Material material;  // Vật liệu riêng của cụm hiệu ứng.

        // Tạo các đường một lần để Render chỉ cập nhật điểm và màu mỗi khung hình.
        void Build()
        {
            if (flows != null) return;
            material = new Material(Resources.Load<Material>("Materials/WeaponStroke"));
            flows = new LineRenderer[FlowCount];
            dust = new LineRenderer[DustCount];
            for (int i = 0; i < FlowCount; i++)
                flows[i] = EffectLines.Create(transform, "Flow" + i, material, Points, 8);
            for (int i = 0; i < DustCount; i++)
                dust[i] = EffectLines.Create(transform, "Dust" + i, material, 2, 9);
        }

        // radius điều chỉnh bề dày, time điều khiển pha chuyển động, strength tăng độ sáng tối đa 1,5 lần.
        public void Render(float radius, float time, float strength)
        {
            Build();
            float brightness = Mathf.Clamp(strength, 1f, 1.5f);
            for (int i = 0; i < FlowCount; i++)
            {
                // Repeat đưa tiến độ về khoảng từ 0 đến dưới 1. Mỗi luồng lệch pha để không cùng biến mất.
                float progress = Mathf.Repeat(time * 0.65f + i * 0.21f, 1f);
                // tail cách đầu dòng tối đa 0,32 chu kỳ.
                // Nhân hai hệ số làm mờ giúp vệt xuất hiện và biến mất êm ở hai đầu.
                float tail = Mathf.Max(0f, progress - 0.32f);
                float fade = Mathf.Clamp01(progress * 8f) * Mathf.Clamp01((1f - progress) * 7f);
                var line = flows[i];
                line.widthMultiplier = radius * 0.055f;
                line.startColor = new Color(0.05f, 0.8f, 0.93f, 0.28f * fade * brightness);
                line.endColor = new Color(0.48f, 1f, 1f, 0.95f * fade * brightness);
                for (int point = 0; point < Points; point++)
                {
                    float u = Mathf.Lerp(tail, progress, point / (float)(Points - 1));
                    // Vừa tăng góc vừa thu bán kính tạo đường xoắn vào tâm.
                    // Tọa độ tính theo kích thước của vòng cha.
                    float angle = i * Mathf.PI * 2f / FlowCount + time * 0.3f + u * 2.4f;
                    line.SetPosition(point, EffectLines.Polar(angle, Mathf.Lerp(0.46f, 0.07f, u)));
                }
            }
            for (int i = 0; i < DustCount; i++)
            {
                // Mỗi hạt có pha lệch nhau 0,618 chu kỳ để chúng không về tâm cùng lúc.
                // Mỗi vệt là một đoạn ngắn gồm hai điểm.
                float progress = Mathf.Repeat(time * 0.9f + i * 0.618f, 1f);
                float angle = i * 2.4f + time * 0.25f + progress * 1.5f;
                float distance = Mathf.Lerp(0.48f, 0.04f, progress);
                float fade = Mathf.Clamp01(progress * 10f) * Mathf.Clamp01((1f - progress) * 8f);
                var line = dust[i];
                line.widthMultiplier = radius * 0.042f;
                line.startColor = new Color(0.1f, 0.85f, 1f, 0.35f * fade);
                line.endColor = new Color(0.8f, 1f, 1f, Mathf.Min(1f, fade * brightness));
                line.SetPosition(0, EffectLines.Polar(angle - 0.035f, Mathf.Min(0.49f, distance + 0.024f)));
                line.SetPosition(1, EffectLines.Polar(angle, distance));
            }
        }

        // Chỉ giải phóng bản vật liệu đã tạo lúc Build. Trong Play, Unity hủy vào cuối khung hình.
        void OnDestroy()
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }

}
