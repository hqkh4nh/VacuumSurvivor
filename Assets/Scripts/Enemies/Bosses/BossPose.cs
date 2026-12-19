using UnityEngine;

namespace VacuumSurvivor
{
    // Tách hình hiển thị của boss khỏi đối tượng gốc để co giãn và xoay hình mà vẫn giữ nguyên vùng va chạm.
    internal sealed class BossPose
    {
        readonly SpriteRenderer source;  // Giữ hình và màu do logic boss cập nhật.
        readonly SpriteRenderer visual;  // Lớp hình con được phép co giãn mà không đổi collider gốc.

        // Sao lại vật liệu và thứ tự vẽ sang hình con.
        // SetParent với false giữ biến đổi cục bộ dưới thân vật lý.
        public BossPose(SpriteRenderer source)
        {
            this.source = source;
            visual = new GameObject("Boss Visual").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(source.transform, false);
            visual.gameObject.layer = source.gameObject.layer;
            visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            // Tắt riêng việc vẽ ở hình gốc, vẫn dùng nó làm nguồn sprite và màu cảnh báo.
            source.forceRenderingOff = true;
        }

        // Đồng bộ hình và màu trước khi áp dụng tư thế tương đối so với đối tượng cha.
        public void Apply(Vector2 offset, Vector2 scale, float angle)
        {
            visual.sprite = source.sprite;
            visual.color = source.color;
            visual.flipX = source.flipX;
            visual.flipY = source.flipY;
            visual.enabled = source.enabled;
            visual.transform.SetLocalPositionAndRotation(offset, Quaternion.Euler(0f, 0f, angle));
            visual.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
