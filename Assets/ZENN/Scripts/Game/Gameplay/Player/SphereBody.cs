using UnityEngine;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class SphereBody : MonoBehaviour
    {
        [Header("Movement & Speed")]
        [Tooltip("Base acceleration applied when pushing the ball.")]
        [Min(0f)]
        [SerializeField] private float acceleration = 25f;
        [SerializeField] private float aiAccelerationMultiplier = 0.25f;

        [Tooltip("Target horizontal top speed (units/sec) where acceleration drops to zero.")]
        [Min(0.01f)]
        [SerializeField] private float topSpeed = 14f;

        [Tooltip("X = normalized speed (0 = stopped, 1 = topSpeed). Y = acceleration multiplier (tapers to 0 at 1).")]
        [SerializeField] private AnimationCurve accelerationBySpeedRatio = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.6f, 0.75f),
            new Keyframe(0.9f, 0.25f),
            new Keyframe(1f, 0f)
        );

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundCheckRadius = 0.2f;
        [SerializeField] private float groundCheckOffset = 0.05f;
        [SerializeField] private bool showGroundGizmo = true;

        private Rigidbody rb;
        private Vector2 pendingMoveInput;

        public bool IsPossessed { get; private set; }

        public bool IsGrounded
        {
            get
            {
                Vector3 checkOrigin = GetGroundCheckOrigin();
                return Physics.CheckSphere(checkOrigin, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
            }
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        public void SetPossessed(bool possessed)
        {
            IsPossessed = possessed;
            if (!possessed)
            {
                pendingMoveInput = Vector2.zero;
            }
        }

        public void SetMoveInput(Vector2 inputDelta)
        {
            pendingMoveInput = IsPossessed ? inputDelta : Vector2.zero;
        }

        public void TeleportTo(Vector3 worldPosition)
        {
            if (rb == null)
                rb = GetComponent<Rigidbody>();

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = worldPosition;
            transform.position = worldPosition;
            pendingMoveInput = Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (!IsPossessed || pendingMoveInput.sqrMagnitude <= 0.0001f) return;

            Camera mainCam = Camera.main;
            if (mainCam == null) return;

            Transform camTransform = mainCam.transform;
            Vector3 camForward = camTransform.forward;
            Vector3 camRight = camTransform.right;

            camForward.y = 0f;
            camRight.y = 0f;

            if (camForward.sqrMagnitude <= 0.0001f || camRight.sqrMagnitude <= 0.0001f) return;

            camForward.Normalize();
            camRight.Normalize();

            Vector2 clampedInput = Vector2.ClampMagnitude(pendingMoveInput, 1f);
            Vector3 moveDirection = camRight * clampedInput.x + camForward * clampedInput.y;

            if (moveDirection.sqrMagnitude <= 0.0001f) return;
            moveDirection.Normalize();

            // Measure current speed along the desired movement direction on the horizontal plane
            Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            float forwardSpeed = Vector3.Dot(horizontalVel, moveDirection);

            float speedRatio = Mathf.Clamp01(forwardSpeed / Mathf.Max(0.01f, topSpeed));
            float curveMultiplier = accelerationBySpeedRatio != null
                ? Mathf.Clamp01(accelerationBySpeedRatio.Evaluate(speedRatio))
                : 1f;

            // Force zero acceleration once at or above topSpeed along this direction
            if (forwardSpeed >= topSpeed)
            {
                curveMultiplier = 0f;
            }

            float inputStrength = clampedInput.magnitude;
            float effectiveAccel = acceleration * curveMultiplier * inputStrength;

            if (effectiveAccel > 0.0001f && IsGrounded)
            {
                rb.AddForce(moveDirection * effectiveAccel, ForceMode.Acceleration);
            }
            else if (!IsGrounded)
            {
                // Apply a small air control force when in the air
                rb.AddForce(moveDirection * (effectiveAccel * aiAccelerationMultiplier), ForceMode.Acceleration);
            }
        }

        private Vector3 GetGroundCheckOrigin()
        {
            float sphereRadius = transform.localScale.y * 0.5f;
            return transform.position + Vector3.down * (sphereRadius + groundCheckOffset);
        }

        private void OnDrawGizmos()
        {
            if (!showGroundGizmo) return;

            bool grounded = Application.isPlaying && rb != null && IsGrounded;
            Gizmos.color = grounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(GetGroundCheckOrigin(), groundCheckRadius);
        }
    }
}