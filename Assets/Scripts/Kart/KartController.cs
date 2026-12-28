using UnityEngine;

namespace IronlineClash.Kart
{
    /// <summary>
    /// Arcade Rigidbody kart controller with drifting and mini-turbo boost.
    /// Keeps input separate so Phase 3 Netcode can feed network input easily.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KartController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private KartInputReader inputReader;
        [SerializeField] private bool useLocalInput = true;

        [Header("Speed & Acceleration")]
        [SerializeField] private float maxSpeed = 24f;
        [SerializeField] private float maxReverseSpeed = 10f;
        [SerializeField] private float acceleration = 32f;
        [SerializeField] private float brakeForce = 42f;
        [SerializeField] private float coastDeceleration = 12f;

        [Header("Steering & Grip")]
        [SerializeField] private float turnRate = 95f;
        [SerializeField] private float minSteerSpeed = 4f;
        [SerializeField] private float normalLateralGrip = 9f;

        [Header("Drifting & Mini-Turbo")]
        [SerializeField] private float minDriftSpeed = 9f;
        [SerializeField] private float driftTurnMultiplier = 1.25f;
        [SerializeField] private float driftLateralGrip = 2.6f;
        [SerializeField] private float tier1ChargeTime = 0.7f;
        [SerializeField] private float tier2ChargeTime = 1.6f;
        [SerializeField] private float tier1BoostBonus = 6f;
        [SerializeField] private float tier2BoostBonus = 11f;
        [SerializeField] private float tier1BoostDuration = 0.6f;
        [SerializeField] private float tier2BoostDuration = 1.0f;

        [Header("Ground Check & Gravity")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundCheckRadius = 0.3f;
        [SerializeField] private float groundCheckDistance = 0.75f;
        [SerializeField] private float extraAirGravity = 18f;

        // Public state read by camera, visuals, and later multiplayer/HUD scripts.
        public float Speed { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / maxSpeed);
        public float ThrottleInput { get; private set; }
        public float SteerInput { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsDrifting { get; private set; }
        public float DriftDirection { get; private set; }
        public int DriftTier { get; private set; }
        public bool IsBoosting => _boostTimer > 0f;

        private Rigidbody _rb;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private bool _driftHeld;
        private float _driftCharge;
        private float _boostTimer;
        private float _boostBonus;

        // Compatibility helpers for Unity 6 (linearVelocity) and Unity 2022.3 (velocity).
        private Vector3 BodyVelocity
        {
#if UNITY_6000_0_OR_NEWER
            get => _rb.linearVelocity;
            set => _rb.linearVelocity = value;
#else
            get => _rb.velocity;
            set => _rb.velocity = value;
#endif
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0f);

#if UNITY_6000_0_OR_NEWER
            _rb.linearDamping = 0.1f;
            _rb.angularDamping = 4f;
#else
            _rb.drag = 0.1f;
            _rb.angularDrag = 4f;
#endif

            if (inputReader == null)
            {
                inputReader = GetComponent<KartInputReader>();
            }

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
        }

        private void Update()
        {
            if (!useLocalInput || inputReader == null) return;

            SetInput(inputReader.Throttle, inputReader.Steer, inputReader.DriftHeld);

            if (inputReader.ResetPressedThisFrame)
            {
                ResetKart(_spawnPosition, _spawnRotation);
            }
        }

        private void FixedUpdate()
        {
            CheckGrounded();
            UpdateBoostTimer(Time.fixedDeltaTime);

            Vector3 velocity = BodyVelocity;
            Vector3 flatVel = new Vector3(velocity.x, 0f, velocity.z);

            ForwardSpeed = Vector3.Dot(flatVel, transform.forward);
            float lateralSpeed = Vector3.Dot(flatVel, transform.right);

            UpdateDriftState(Time.fixedDeltaTime);
            ApplySteering(Time.fixedDeltaTime);

            if (IsGrounded)
            {
                flatVel = ApplyDriveAndGrip(flatVel, ForwardSpeed, lateralSpeed, Time.fixedDeltaTime);
                velocity.x = flatVel.x;
                velocity.z = flatVel.z;
            }
            else
            {
                // Keep jumps snappy instead of floaty.
                velocity.y -= extraAirGravity * Time.fixedDeltaTime;
            }

            BodyVelocity = velocity;
            Speed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        }

        /// <summary>
        /// Sets driving input externally (used by local InputReader now, and Netcode later).
        /// </summary>
        public void SetInput(float throttle, float steer, bool driftHeld)
        {
            ThrottleInput = Mathf.Clamp(throttle, -1f, 1f);
            SteerInput = Mathf.Clamp(steer, -1f, 1f);
            _driftHeld = driftHeld;
        }

        /// <summary>
        /// Moves the kart back to a spawn transform and clears momentum/drift state.
        /// </summary>
        public void ResetKart(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            BodyVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            IsDrifting = false;
            DriftDirection = 0f;
            DriftTier = 0;
            _driftCharge = 0f;
            _boostTimer = 0f;
            _boostBonus = 0f;
        }

        private void CheckGrounded()
        {
            // Cast from inside the kart body downward toward the ground plane.
            Vector3 origin = transform.position + Vector3.up * 0.65f;
            IsGrounded = Physics.SphereCast(
                origin,
                groundCheckRadius,
                Vector3.down,
                out _,
                groundCheckDistance,
                groundMask,
                QueryTriggerInteraction.Ignore);
        }

        private void UpdateBoostTimer(float dt)
        {
            if (_boostTimer <= 0f) return;

            _boostTimer -= dt;
            if (_boostTimer <= 0f)
            {
                _boostTimer = 0f;
                _boostBonus = 0f;
            }
        }

        private void UpdateDriftState(float dt)
        {
            bool canStayDrifting = IsGrounded && _driftHeld && ForwardSpeed > minDriftSpeed;

            if (!IsDrifting)
            {
                if (canStayDrifting && Mathf.Abs(SteerInput) > 0.1f)
                {
                    IsDrifting = true;
                    DriftDirection = Mathf.Sign(SteerInput);
                    _driftCharge = 0f;
                    DriftTier = 0;
                }
                return;
            }

            if (canStayDrifting)
            {
                // Charge faster when steering into the drift direction.
                float intoDrift = Mathf.Clamp01(0.5f + 0.5f * SteerInput * DriftDirection);
                _driftCharge += dt * Mathf.Lerp(0.65f, 1.35f, intoDrift);

                if (_driftCharge >= tier2ChargeTime) DriftTier = 2;
                else if (_driftCharge >= tier1ChargeTime) DriftTier = 1;
            }
            else
            {
                // Releasing a charged drift grants a mini-turbo boost.
                if (DriftTier == 2) StartBoost(tier2BoostBonus, tier2BoostDuration);
                else if (DriftTier == 1) StartBoost(tier1BoostBonus, tier1BoostDuration);

                IsDrifting = false;
                DriftDirection = 0f;
                _driftCharge = 0f;
                DriftTier = 0;
            }
        }

        private void StartBoost(float bonusSpeed, float duration)
        {
            _boostBonus = Mathf.Max(_boostBonus, bonusSpeed);
            _boostTimer = Mathf.Max(_boostTimer, duration);

            // Give an immediate forward kick for crisp feel.
            Vector3 velocity = BodyVelocity;
            Vector3 flatVel = new Vector3(velocity.x, 0f, velocity.z);
            float boostedForward = Mathf.Max(Vector3.Dot(flatVel, transform.forward), maxSpeed * 0.75f) + bonusSpeed * 0.5f;
            float lateral = Vector3.Dot(flatVel, transform.right);
            Vector3 kicked = transform.forward * boostedForward + transform.right * lateral;
            BodyVelocity = new Vector3(kicked.x, velocity.y, kicked.z);
        }

        private void ApplySteering(float dt)
        {
            float speedFactor = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / minSteerSpeed);
            if (speedFactor <= 0.01f) return;

            float steerAmount;
            float reverseSign = 1f;

            if (IsDrifting)
            {
                // Lock drift direction, while letting the player tighten or widen the arc.
                float blended = DriftDirection * 0.65f + SteerInput * 0.55f;
                steerAmount = Mathf.Clamp(blended, -1.2f, 1.2f) * turnRate * driftTurnMultiplier;
            }
            else
            {
                steerAmount = SteerInput * turnRate;
                if (ForwardSpeed < -0.1f) reverseSign = -1f;
            }

            float yawDelta = steerAmount * speedFactor * reverseSign * dt;
            _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawDelta, 0f));
        }

        private Vector3 ApplyDriveAndGrip(Vector3 flatVel, float forwardSpeed, float lateralSpeed, float dt)
        {
            float targetMaxForward = maxSpeed + _boostBonus;

            if (ThrottleInput > 0.01f || IsBoosting)
            {
                float throttle = IsBoosting ? Mathf.Max(ThrottleInput, 1f) : ThrottleInput;
                float accel = IsBoosting ? acceleration * 1.45f : acceleration;
                forwardSpeed += accel * throttle * dt;
            }
            else if (ThrottleInput < -0.01f)
            {
                // Strong braking when moving forward, then reverse.
                float force = forwardSpeed > 1f ? brakeForce : acceleration * 0.7f;
                forwardSpeed += force * ThrottleInput * dt;
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, coastDeceleration * dt);
            }

            // Clamp speed smoothly so boost tapers down instead of snapping hard.
            if (forwardSpeed > targetMaxForward)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetMaxForward, 18f * dt);
            }
            forwardSpeed = Mathf.Max(forwardSpeed, -maxReverseSpeed);

            // Cancel sideways sliding based on normal vs drift grip.
            float grip = IsDrifting ? driftLateralGrip : normalLateralGrip;
            lateralSpeed *= Mathf.Clamp01(1f - grip * dt);

            return transform.forward * forwardSpeed + transform.right * lateralSpeed;
        }
    }
}
