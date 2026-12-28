using IronlineClash.Kart;
using UnityEngine;

namespace IronlineClash.CameraSystem
{
    /// <summary>
    /// Smooth arcade follow camera with gentle look-ahead, boost FOV kick,
    /// and SphereCast pull-in so arena walls do not block the view.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class KartFollowCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private KartController targetKart;

        [Header("Offset & Smoothing")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 3.6f, -7.8f);
        [SerializeField] private float lookAheadHeight = 1.15f;
        [SerializeField] private float lookAheadDistance = 2.4f;
        [SerializeField] private float positionSmoothTime = 0.12f;
        [SerializeField] private float rotationSmoothSpeed = 8f;

        [Header("FOV Feel")]
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float maxSpeedFov = 70f;
        [SerializeField] private float boostFov = 78f;
        [SerializeField] private float fovSmoothSpeed = 6f;

        [Header("Wall Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.35f;
        [SerializeField] private float minDistance = 2.0f;

        private Camera _cam;
        private Vector3 _positionVelocity;
        private float _currentYaw;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.fieldOfView = baseFov;
        }

        private void Start()
        {
            if (target != null)
            {
                _currentYaw = target.eulerAngles.y;
                SnapToTarget();
            }
        }

        /// <summary>
        /// Assigns a kart target at runtime (useful after Phase 3 network spawning).
        /// </summary>
        public void SetTarget(Transform newTarget, KartController kart = null)
        {
            target = newTarget;
            targetKart = kart != null ? kart : newTarget.GetComponent<KartController>();
            _positionVelocity = Vector3.zero;
            if (target != null)
            {
                _currentYaw = target.eulerAngles.y;
                SnapToTarget();
            }
        }

        private void SnapToTarget()
        {
            Quaternion yawRot = Quaternion.Euler(0f, _currentYaw, 0f);
            transform.position = target.position + yawRot * followOffset;
            transform.LookAt(target.position + Vector3.up * lookAheadHeight);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dt = Time.deltaTime;

            // Smoothly trail behind the kart yaw.
            _currentYaw = Mathf.LerpAngle(_currentYaw, target.eulerAngles.y, rotationSmoothSpeed * dt);
            Quaternion yawRot = Quaternion.Euler(0f, _currentYaw, 0f);

            Vector3 pivot = target.position + Vector3.up * lookAheadHeight;
            Vector3 desiredPos = target.position + yawRot * followOffset;

            // Pull camera forward if an arena wall sits between pivot and camera.
            Vector3 toCamera = desiredPos - pivot;
            float desiredDist = toCamera.magnitude;
            if (desiredDist > 0.01f)
            {
                Vector3 dir = toCamera / desiredDist;
                if (Physics.SphereCast(
                    pivot,
                    collisionRadius,
                    dir,
                    out RaycastHit hit,
                    desiredDist,
                    collisionMask,
                    QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform != target && !hit.transform.IsChildOf(target))
                    {
                        float safeDist = Mathf.Max(minDistance, hit.distance - 0.2f);
                        desiredPos = pivot + dir * safeDist;
                    }
                }
            }

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPos,
                ref _positionVelocity,
                positionSmoothTime);

            Vector3 lookPoint = pivot + target.forward * lookAheadDistance;
            Quaternion targetRot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSmoothSpeed * dt);

            UpdateFov(dt);
        }

        private void UpdateFov(float dt)
        {
            if (targetKart == null) return;

            float targetFov = targetKart.IsBoosting
                ? boostFov
                : Mathf.Lerp(baseFov, maxSpeedFov, targetKart.NormalizedSpeed);

            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovSmoothSpeed * dt);
        }
    }
}
