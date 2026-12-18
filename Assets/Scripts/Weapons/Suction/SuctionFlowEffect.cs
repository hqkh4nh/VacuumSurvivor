using UnityEngine;

namespace VacuumSurvivor
{
    /// Vẽ luồng xoáy và vệt bụi chuyển động vào trong. Cả lực hút và kỹ năng E đều dùng được hiệu ứng này.
    public class SuctionFlowEffect : MonoBehaviour
    {
        const int FlowCount = 5;
        const int DustCount = 10;
        const int Points = 18;
        LineRenderer[] flows;
        LineRenderer[] dust;
        Material material;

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

        public void Render(float radius, float time, float strength)
        {
            Build();
            float brightness = Mathf.Clamp(strength, 1f, 1.5f);
            for (int i = 0; i < FlowCount; i++)
            {
                // Repeat đưa tiến độ về khoảng từ 0 đến dưới 1. Mỗi luồng lệch pha để không cùng biến mất.
                float progress = Mathf.Repeat(time * 0.65f + i * 0.21f, 1f);
                float tail = Mathf.Max(0f, progress - 0.32f);
                float fade = Mathf.Clamp01(progress * 8f) * Mathf.Clamp01((1f - progress) * 7f);
                var line = flows[i];
                line.widthMultiplier = radius * 0.055f;
                line.startColor = new Color(0.05f, 0.8f, 0.93f, 0.28f * fade * brightness);
                line.endColor = new Color(0.48f, 1f, 1f, 0.95f * fade * brightness);
                for (int point = 0; point < Points; point++)
                {
                    float u = Mathf.Lerp(tail, progress, point / (float)(Points - 1));
                    // Vừa tăng góc vừa thu bán kính tạo đường xoắn vào tâm. Tọa độ tính theo kích thước của vòng cha.
                    float angle = i * Mathf.PI * 2f / FlowCount + time * 0.3f + u * 2.4f;
                    line.SetPosition(point, EffectLines.Polar(angle, Mathf.Lerp(0.46f, 0.07f, u)));
                }
            }
            for (int i = 0; i < DustCount; i++)
            {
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

        void OnDestroy()
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }

}
