using UnityEngine;
using UnityEngine.InputSystem;

namespace IronlineClash.Kart
{
    /// <summary>
    /// Reads player driving and combat input using the Unity Input System.
    /// Phase 2 moves Drift to Left Shift and binds Space to Fire (1/2/3 switch weapons).
    /// </summary>
    public class KartInputReader : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool DriftHeld { get; private set; }
        public bool ResetPressedThisFrame { get; private set; }

        public bool FireHeld { get; private set; }
        public bool FirePressedThisFrame { get; private set; }
        public int RequestedWeaponSlot { get; private set; } = -1;

        private InputAction _moveAction;
        private InputAction _driftAction;
        private InputAction _resetAction;
        private InputAction _fireAction;
        private InputAction _slot1Action;
        private InputAction _slot2Action;
        private InputAction _slot3Action;

        private void Awake()
        {
            // Move: WASD, Arrow keys, or Gamepad left stick.
            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            // Drift: Left Shift or Gamepad right bumper (Space is now Fire).
            _driftAction = new InputAction("Drift", InputActionType.Button);
            _driftAction.AddBinding("<Keyboard>/leftShift");
            _driftAction.AddBinding("<Gamepad>/rightShoulder");

            // Fire: Space or Gamepad right trigger.
            _fireAction = new InputAction("Fire", InputActionType.Button);
            _fireAction.AddBinding("<Keyboard>/space");
            _fireAction.AddBinding("<Gamepad>/rightTrigger");

            // Weapon switching: 1, 2, 3 keys.
            _slot1Action = new InputAction("WeaponSlot1", InputActionType.Button, "<Keyboard>/1");
            _slot2Action = new InputAction("WeaponSlot2", InputActionType.Button, "<Keyboard>/2");
            _slot3Action = new InputAction("WeaponSlot3", InputActionType.Button, "<Keyboard>/3");

            // Quick reset to spawn point during local testing: R key.
            _resetAction = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");
        }

        private void OnEnable()
        {
            _moveAction.Enable();
            _driftAction.Enable();
            _fireAction.Enable();
            _slot1Action.Enable();
            _slot2Action.Enable();
            _slot3Action.Enable();
            _resetAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.Disable();
            _driftAction.Disable();
            _fireAction.Disable();
            _slot1Action.Disable();
            _slot2Action.Disable();
            _slot3Action.Disable();
            _resetAction.Disable();
        }

        private void OnDestroy()
        {
            _moveAction.Dispose();
            _driftAction.Dispose();
            _fireAction.Dispose();
            _slot1Action.Dispose();
            _slot2Action.Dispose();
            _slot3Action.Dispose();
            _resetAction.Dispose();
        }

        private void Update()
        {
            Vector2 move = _moveAction.ReadValue<Vector2>();
            Throttle = Mathf.Clamp(move.y, -1f, 1f);
            Steer = Mathf.Clamp(move.x, -1f, 1f);
            DriftHeld = _driftAction.IsPressed();
            ResetPressedThisFrame = _resetAction.WasPressedThisFrame();

            FireHeld = _fireAction.IsPressed();
            FirePressedThisFrame = _fireAction.WasPressedThisFrame();

            RequestedWeaponSlot = -1;
            if (_slot1Action.WasPressedThisFrame()) RequestedWeaponSlot = 0;
            else if (_slot2Action.WasPressedThisFrame()) RequestedWeaponSlot = 1;
            else if (_slot3Action.WasPressedThisFrame()) RequestedWeaponSlot = 2;
        }
    }
}
