using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MatchstickAndInk
{
    /// <summary>
    /// Unified input reader combining Unity's Input System (Keyboard & Gamepad) with optional mobile HUD touch buttons.
    /// Place once in the scene (e.g., on the Managers object).
    /// </summary>
    [DefaultExecutionOrder(-100)]
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        [Header("Debug / Diagnostics")]
        [SerializeField] private bool enableGamepad = true;

        private float _mobileHorizontal;
        private bool _mobileJumpHeld;
        private bool _mobileJumpDown;
        private bool _mobileAbilityDown;
        private bool _mobileDashDown;
        private bool _mobileSwitchDown;
        private bool _mobileResonanceDown;

        private bool _prevGamepadJumpHeld;

        public float Horizontal { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool AbilityPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool SwitchPressed { get; private set; }
        public bool ResonancePressed { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                Horizontal = 0f;
                JumpPressed = false;
                JumpHeld = false;
                AbilityPressed = false;
                DashPressed = false;
                SwitchPressed = false;
                ResonancePressed = false;
                _mobileJumpDown = false;
                _mobileAbilityDown = false;
                _mobileDashDown = false;
                _mobileSwitchDown = false;
                _mobileResonanceDown = false;
                return;
            }

            float moveX = 0f;
            bool jumpDown = _mobileJumpDown;
            bool jumpHold = _mobileJumpHeld;
            bool abilityDown = _mobileAbilityDown;
            bool dashDown = _mobileDashDown;
            bool switchDown = _mobileSwitchDown;
            bool resonanceDown = _mobileResonanceDown;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;

                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    jumpDown = true;
                if (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed)
                    jumpHold = true;

                if (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                    abilityDown = true;

                if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
                    dashDown = true;

                if (kb.tabKey.wasPressedThisFrame)
                    switchDown = true;

                if (kb.rKey.wasPressedThisFrame)
                    resonanceDown = true;
            }

            if (enableGamepad && Gamepad.current != null)
            {
                Gamepad gp = Gamepad.current;
                float stickX = gp.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.2f)
                    moveX = Mathf.Clamp(moveX + stickX, -1f, 1f);
                else if (gp.dpad.left.isPressed)
                    moveX = -1f;
                else if (gp.dpad.right.isPressed)
                    moveX = 1f;

                bool gpJump = gp.buttonSouth.isPressed;
                if (gpJump && !_prevGamepadJumpHeld) jumpDown = true;
                if (gpJump) jumpHold = true;
                _prevGamepadJumpHeld = gpJump;

                if (gp.buttonWest.wasPressedThisFrame) abilityDown = true;
                if (gp.buttonEast.wasPressedThisFrame) dashDown = true;
                if (gp.buttonNorth.wasPressedThisFrame) switchDown = true;
                if (gp.rightShoulder.wasPressedThisFrame || gp.leftShoulder.wasPressedThisFrame) resonanceDown = true;
            }
#else
            moveX = Input.GetAxisRaw("Horizontal");
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                jumpDown = true;
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                jumpHold = true;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
                abilityDown = true;
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
                dashDown = true;
            if (Input.GetKeyDown(KeyCode.Tab))
                switchDown = true;
            if (Input.GetKeyDown(KeyCode.R))
                resonanceDown = true;
#endif

            if (Mathf.Abs(_mobileHorizontal) > 0.05f)
                moveX = Mathf.Clamp(_mobileHorizontal, -1f, 1f);

            Horizontal = Mathf.Clamp(moveX, -1f, 1f);
            JumpPressed = jumpDown;
            JumpHeld = jumpHold;
            AbilityPressed = abilityDown;
            DashPressed = dashDown;
            SwitchPressed = switchDown;
            ResonancePressed = resonanceDown;
        }

        private void LateUpdate()
        {
            // Clear one-frame mobile button triggers after all Update() consumers have read them.
            _mobileJumpDown = false;
            _mobileAbilityDown = false;
            _mobileDashDown = false;
            _mobileSwitchDown = false;
            _mobileResonanceDown = false;
        }

        public void SetMobileMove(float direction)
        {
            _mobileHorizontal = Mathf.Clamp(direction, -1f, 1f);
        }

        public void SetMobileJumpHeld(bool held)
        {
            if (held && !_mobileJumpHeld)
                _mobileJumpDown = true;
            _mobileJumpHeld = held;
        }

        public void TriggerMobileAbility() => _mobileAbilityDown = true;
        public void TriggerMobileDash() => _mobileDashDown = true;
        public void TriggerMobileSwitch() => _mobileSwitchDown = true;
        public void TriggerMobileResonance() => _mobileResonanceDown = true;
    }
}
