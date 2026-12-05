using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Soul
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Color Slate = new Color(.06f, .095f, .11f);
        static readonly Color Amber = new Color(.57f, .34f, .12f);
        Button button;
        bool hovered;

        void Awake() => button = GetComponent<Button>();
        void OnEnable() => Refresh();
        void OnDisable() => hovered = false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = (eventData is not UnityEngine.InputSystem.UI.ExtendedPointerEventData pointer ||
                 pointer.pointerType == UnityEngine.InputSystem.UI.UIPointerType.MouseOrPen);
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Refresh();
        }

        void Refresh() => button.image.color = hovered && button.IsInteractable() ? Amber : Slate;
    }
}
