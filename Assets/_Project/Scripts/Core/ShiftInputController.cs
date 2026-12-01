using HoldShift.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldShift.Core
{
    [DisallowMultipleComponent]
    public sealed class ShiftInputController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private PressHoldTracker pointer;
        [SerializeField] private string holdActionName = "Player/Hold";

        private InputAction holdAction;
        private bool hasFocus = true;

        public bool IsHeld => hasFocus &&
            ((holdAction != null && holdAction.IsPressed()) ||
             (pointer != null && pointer.IsPressed));

        private void OnEnable()
        {
            holdAction = controls != null ? controls.FindAction(holdActionName, true) : null;
            holdAction?.Enable();
        }

        private void OnDisable()
        {
            holdAction?.Disable();
            holdAction = null;
            pointer?.Reset();
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            if (!focused)
            {
                pointer?.Reset();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            hasFocus = !paused;
            if (paused)
            {
                pointer?.Reset();
            }
        }
    }
}
