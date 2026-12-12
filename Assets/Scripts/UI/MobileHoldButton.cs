using UnityEngine;
using UnityEngine.EventSystems;

namespace MatchstickAndInk
{
    /// <summary>
    /// Pointer-hold / tap bridge connecting uGUI touch buttons to GameInput for mobile testing.
    /// </summary>
    public class MobileHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum ButtonAction
        {
            MoveLeft,
            MoveRight,
            Jump,
            Ability,
            Dash,
            Switch,
            Resonance
        }

        [SerializeField] private ButtonAction action = ButtonAction.Jump;
        private bool _isPressed;

        public void Configure(ButtonAction buttonAction)
        {
            action = buttonAction;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            if (GameInput.Instance == null) return;

            switch (action)
            {
                case ButtonAction.MoveLeft:
                    GameInput.Instance.SetMobileMove(-1f);
                    break;
                case ButtonAction.MoveRight:
                    GameInput.Instance.SetMobileMove(1f);
                    break;
                case ButtonAction.Jump:
                    GameInput.Instance.SetMobileJumpHeld(true);
                    break;
                case ButtonAction.Ability:
                    GameInput.Instance.TriggerMobileAbility();
                    break;
                case ButtonAction.Dash:
                    GameInput.Instance.TriggerMobileDash();
                    break;
                case ButtonAction.Switch:
                    GameInput.Instance.TriggerMobileSwitch();
                    break;
                case ButtonAction.Resonance:
                    GameInput.Instance.TriggerMobileResonance();
                    break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isPressed) Release();
        }

        private void Release()
        {
            _isPressed = false;
            if (GameInput.Instance == null) return;

            if (action == ButtonAction.MoveLeft || action == ButtonAction.MoveRight)
            {
                GameInput.Instance.SetMobileMove(0f);
            }
            else if (action == ButtonAction.Jump)
            {
                GameInput.Instance.SetMobileJumpHeld(false);
            }
        }
    }
}
