using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Smooth unscaled hover, focus, and press scale feedback for uGUI buttons.
    [RequireComponent(typeof(Selectable))]
    public sealed class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] float hoverScale = 1.045f;
        [SerializeField] float pressedScale = 0.965f;
        [SerializeField] float speed = 16f;

        Selectable selectable;
        Vector3 baseScale = Vector3.one;
        bool hovered;
        bool selected;
        bool pressed;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            hovered = selected = pressed = false;
            transform.localScale = baseScale;
        }

        void Update()
        {
            bool active = selectable == null || selectable.interactable;
            float factor = !active ? 1f : pressed ? pressedScale : (hovered || selected) ? hoverScale : 1f;
            Vector3 target = baseScale * factor;
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, target, t);
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) pressed = true;
        }
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) { selected = false; pressed = false; }
    }
}
