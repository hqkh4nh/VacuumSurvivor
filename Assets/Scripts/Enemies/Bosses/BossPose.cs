using UnityEngine;

namespace VacuumSurvivor
{
    internal sealed class BossPose
    {
        readonly SpriteRenderer source;
        readonly SpriteRenderer visual;

        public BossPose(SpriteRenderer source)
        {
            this.source = source;
            visual = new GameObject("Boss Visual").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(source.transform, false);
            visual.gameObject.layer = source.gameObject.layer;
            visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            source.forceRenderingOff = true;
        }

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
