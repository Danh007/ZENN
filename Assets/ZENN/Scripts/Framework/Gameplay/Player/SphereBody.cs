/*
 * SphereBody: the player ball's physics.
 * - Grounded: input spins the ball, and friction turns the spin into movement.
 * - Airborne: input pushes the ball directly, and the spin follows the velocity.
 * - Top speed is rotationSpeed x ball radius.
 * - Needs a high-friction physics material, and a groundMask that excludes the player's layer.
 */
using UnityEngine;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class SphereBody : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Constants-------------------------------
        // How long full input takes to reach top spin, before friction limits it
        private const float SpinUpSeconds = 0.2f;

        //---------------------------Public API-------------------------------
        public bool IsPossessed { get; private set; }
        public bool HasMoveInput => pendingMoveInput.sqrMagnitude > 0.0001f;

        public bool IsGrounded => Physics.CheckSphere(
            GetGroundCheckOrigin(), groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);

        //---------------------------Inspector Configuration------------------------------
        [Header("Movement")]
        [Tooltip("Top spin speed on the ground (radians/sec).")]
        [Min(0f)]
        [SerializeField] private float rotationSpeed = 28f;

        [Tooltip("Push strength in the air (units/sec²).")]
        [Min(0f)]
        [SerializeField] private float airControl = 6f;

        [Header("Ground Detection")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundCheckRadius = 0.2f;
        [SerializeField] private float groundCheckOffset = 0.05f;
        [SerializeField] private bool showGroundGizmo = true;

        //---------------------------Runtime State-------------------------------
        private Rigidbody rb;
        private Vector2 pendingMoveInput;

        //---------------------------Helpers-------------------------------
        private float Radius => transform.localScale.y * 0.5f;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            // Set here so Inspector changes apply during Play
            rb.maxAngularVelocity = rotationSpeed;

            Vector3 moveDirection = GetCameraRelativeInput();

            if (IsGrounded)
            {
                Roll(moveDirection);
            }
            else
            {
                SteerInAir(moveDirection);
            }
        }

        private void OnDrawGizmos()
        {
            if (!showGroundGizmo) return;

            Gizmos.color = Application.isPlaying && IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(GetGroundCheckOrigin(), groundCheckRadius);
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Controller Input-------------------------------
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

        // Flat world direction; its length (0 to 1) is how hard the player is pushing
        private Vector3 GetCameraRelativeInput()
        {
            Camera mainCam = Camera.main;
            if (mainCam == null) return Vector3.zero;

            Vector3 forward = Vector3.ProjectOnPlane(mainCam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(mainCam.transform.right, Vector3.up).normalized;
            Vector2 input = Vector2.ClampMagnitude(pendingMoveInput, 1f);

            return right * input.x + forward * input.y;
        }

        //---------------------------Movement-------------------------------
        private void Roll(Vector3 moveDirection)
        {
            Vector3 spinAxis = Vector3.Cross(Vector3.up, moveDirection);
            rb.AddTorque(spinAxis * (rotationSpeed / SpinUpSeconds), ForceMode.Acceleration);
        }

        private void SteerInAir(Vector3 moveDirection)
        {
            Vector3 flatVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

            // No extra push once already at top speed in that direction
            if (Vector3.Dot(flatVelocity, moveDirection.normalized) < rotationSpeed * Radius)
            {
                rb.AddForce(moveDirection * airControl, ForceMode.Acceleration);
            }

            // Matches spin to travel so landing doesn't jerk the ball
            rb.angularVelocity = Vector3.Cross(Vector3.up, flatVelocity) / Radius;
        }

        //---------------------------Teleporting-------------------------------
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

        //---------------------------Ground Detection-------------------------------
        private Vector3 GetGroundCheckOrigin()
        {
            return transform.position + Vector3.down * (Radius + groundCheckOffset);
        }
    }
}