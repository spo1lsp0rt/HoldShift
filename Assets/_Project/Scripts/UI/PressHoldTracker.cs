using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldShift.UI
{
    /// <summary>
    /// Tells whether the left pointer button is held on this UI element and has not been released or dragged off.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PressHoldTracker : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }

        private void OnDisable()
        {
            Reset();
        }

        public void Reset()
        {
            IsPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                IsPressed = true;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Reset();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsPressed = false;
        }
    }
}
