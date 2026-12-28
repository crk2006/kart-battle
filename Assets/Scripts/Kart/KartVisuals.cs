using UnityEngine;

namespace IronlineClash.Kart
{
    /// <summary>
    /// Simple placeholder visual feedback: spins wheels, turns front wheels,
    /// tilts chassis during turns/drifts, and tints drift indicator strips by tier.
    /// </summary>
    public class KartVisuals : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private KartController kart;
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform[] frontWheelSteerPivots;
        [SerializeField] private Transform[] wheelMeshes;
        [SerializeField] private Renderer[] driftIndicatorRenderers;

        [Header("Feel Settings")]
        [SerializeField] private float wheelRadius = 0.35f;
        [SerializeField] private float maxFrontWheelAngle = 28f;
        [SerializeField] private float maxRollAngle = 6f;
        [SerializeField] private float maxPitchAngle = 3.5f;
        [SerializeField] private float driftYawOffset = 10f;
        [SerializeField] private float smoothSpeed = 10f;

        private float _spinAngle;
        private float _currentSteer;
        private float _currentRoll;
        private float _currentPitch;
        private float _currentYaw;
        private MaterialPropertyBlock _propBlock;
        private int _lastDriftTier = -1;
        private bool _lastBoosting;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (kart == null) kart = GetComponent<KartController>();
            _propBlock = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (kart == null) return;

            float dt = Time.deltaTime;
            UpdateWheels(dt);
            UpdateBodyTilt(dt);
            UpdateDriftIndicators();
        }

        private void UpdateWheels(float dt)
        {
            // Spin all wheels based on forward speed.
            float circumference = 2f * Mathf.PI * Mathf.Max(0.05f, wheelRadius);
            _spinAngle += (kart.ForwardSpeed / circumference) * 360f * dt;

            if (wheelMeshes != null)
            {
                for (int i = 0; i < wheelMeshes.Length; i++)
                {
                    if (wheelMeshes[i] != null)
                    {
                        wheelMeshes[i].localRotation = Quaternion.Euler(_spinAngle, 0f, 90f);
                    }
                }
            }

            // Pivot front wheels left/right.
            float targetSteer = kart.SteerInput * maxFrontWheelAngle;
            _currentSteer = Mathf.Lerp(_currentSteer, targetSteer, smoothSpeed * dt);

            if (frontWheelSteerPivots != null)
            {
                for (int i = 0; i < frontWheelSteerPivots.Length; i++)
                {
                    if (frontWheelSteerPivots[i] != null)
                    {
                        frontWheelSteerPivots[i].localRotation = Quaternion.Euler(0f, _currentSteer, 0f);
                    }
                }
            }
        }

        private void UpdateBodyTilt(float dt)
        {
            if (bodyPivot == null) return;

            float targetRoll = -kart.SteerInput * maxRollAngle * kart.NormalizedSpeed;
            float targetPitch = -kart.ThrottleInput * maxPitchAngle;
            float targetYaw = kart.IsDrifting ? kart.DriftDirection * driftYawOffset : 0f;

            _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, smoothSpeed * dt);
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, smoothSpeed * dt);
            _currentYaw = Mathf.Lerp(_currentYaw, targetYaw, smoothSpeed * dt);

            bodyPivot.localRotation = Quaternion.Euler(_currentPitch, _currentYaw, _currentRoll);
        }

        private void UpdateDriftIndicators()
        {
            if (driftIndicatorRenderers == null || driftIndicatorRenderers.Length == 0) return;

            if (kart.DriftTier == _lastDriftTier && kart.IsBoosting == _lastBoosting) return;
            _lastDriftTier = kart.DriftTier;
            _lastBoosting = kart.IsBoosting;

            Color color;
            if (kart.IsBoosting) color = new Color(0.15f, 0.9f, 1f);        // Cyan boost
            else if (kart.DriftTier == 2) color = new Color(1f, 0.4f, 0.05f); // Orange Tier 2
            else if (kart.DriftTier == 1) color = new Color(1f, 0.85f, 0.1f); // Amber Tier 1
            else color = new Color(0.22f, 0.24f, 0.28f);                      // Idle dark steel

            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(ColorId, color);

            for (int i = 0; i < driftIndicatorRenderers.Length; i++)
            {
                if (driftIndicatorRenderers[i] != null)
                {
                    driftIndicatorRenderers[i].SetPropertyBlock(_propBlock);
                }
            }
        }
    }
}
