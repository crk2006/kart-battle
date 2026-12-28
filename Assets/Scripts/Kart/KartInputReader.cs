using UnityEngine;
using UnityEngine.InputSystem;

namespace IronlineClash.Kart
{
    /// <summary>
    /// Reads player driving input using the Unity Input System.
    /// Creates bindings in code so Phase 1 works immediately without extra asset wiring.
    /// </summary>
    public class KartInputReader : MonoBehaviour
    {
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool DriftHeld { get; private set; }
        public bool ResetPressedThisFrame { get; private set; }

        private InputAction _moveAction;
        private InputAction _driftAction;
        private InputAction _resetAction;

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

            // Drift: Space, Left Shift, or Gamepad right bumper.
            _driftAction = new InputAction("Drift", InputActionType.Button);
            _driftAction.AddBinding("<Keyboard>/space");
            _driftAction.AddBinding("<Keyboard>/leftShift");
            _driftAction.AddBinding("<Gamepad>/rightShoulder");

            // Quick respawn to spawn point during local testing: R key.
            _resetAction = new InputAction("Reset", InputActionType.Button);
            _resetAction.AddBinding("<Keyboard>/r");
        }

        private void OnEnable()
        {
            _moveAction.Enable();
            _driftAction.Enable();
            _resetAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.Disable();
            _driftAction.Disable();
            _resetAction.Disable();
        }

        private void OnDestroy()
        {
            _moveAction.Dispose();
            _driftAction.Dispose();
            _resetAction.Dispose();
        }

        private void Update()
        {
            Vector2 move = _moveAction.ReadValue<Vector2>();
            Throttle = Mathf.Clamp(move.y, -1f, 1f);
            Steer = Mathf.Clamp(move.x, -1f, 1f);
            DriftHeld = _driftAction.IsPressed();
            ResetPressedThisFrame = _resetAction.WasPressedThisFrame();
        }
    }
}
