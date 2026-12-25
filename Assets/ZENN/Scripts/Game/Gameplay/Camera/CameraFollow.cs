/*
 * CameraFollow: follows the ball, swings behind it at speed, and snaps into place on respawn.
 */

using UnityEngine;
namespace ZENN.Gameplay
{
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Leave empty to auto-find the player in the scene.")]
        [SerializeField] private Transform playerTransform;

        [Header("1. Distance & Height")]
        [Tooltip("Desired distance from the ball.")]
        [Min(0.1f)]
        [SerializeField] private float followDistance = 8f;

        [Tooltip("How high above the ball's position the camera sits.")]
        [SerializeField] private float heightOffset = 3f;

        [Tooltip("How snappy/elastic the position follow is (higher = tighter, lower = looser).")]
        [Min(0.01f)]
        [SerializeField] private float followElasticity = 6f;

        [Header("2. Center Framing")]
        [Tooltip("How snappy/elastic the camera turns to keep the ball centered (higher = tighter, lower = looser).")]
        [Min(0.01f)]
        [SerializeField] private float aimElasticity = 10f;

        [Header("3. Speed-Driven Trail Orbit")]
        [Tooltip("Maps ball horizontal speed (X) to how strongly the camera wants to sit behind the ball (Y).")]
        [SerializeField] private AnimationCurve speedToTrailInfluence = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(3f, 0.15f),
            new Keyframe(12f, 0.85f),
            new Keyframe(20f, 1f)
        );

        [Tooltip("Max orbit turn rate (degrees/sec) when curve influence is 1.")]
        [Min(0f)]
        [SerializeField] private float maxTrailOrbitSpeed = 120f;

        private Rigidbody playerRigidbody;

        private LevelStateManager levelState;

        private void Start()
        {
            if (playerTransform == null)
            {
                var player = FindAnyObjectByType<SphereBody>();
                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }

            if (playerTransform != null && playerRigidbody == null)
            {
                playerRigidbody = playerTransform.GetComponent<Rigidbody>();
                if (playerRigidbody == null)
                {
                    playerRigidbody = playerTransform.GetComponentInParent<Rigidbody>();
                }
                if (playerRigidbody == null)
                {
                    playerRigidbody = playerTransform.GetComponentInChildren<Rigidbody>();
                }
            }
            levelState = LevelStateManager.Current;
            if (levelState != null)
                levelState.PlayerRespawned += SnapBehind;
        }

        private void FixedUpdate()
        {
            if (playerTransform == null) return;

            float dt = Time.fixedDeltaTime;

            // Current horizontal direction from the ball to the camera
            Vector3 flatOffset = new Vector3(
                transform.position.x - playerTransform.position.x,
                0f,
                transform.position.z - playerTransform.position.z
            );

            Vector3 horizontalDir = flatOffset.sqrMagnitude > 0.0001f
                ? flatOffset.normalized
                : -Vector3.forward;

            // Additive speed-based orbit toward the trailing direction behind the ball
            if (playerRigidbody != null && speedToTrailInfluence != null && maxTrailOrbitSpeed > 0f)
            {
                Vector3 horizontalVel = new Vector3(
                    playerRigidbody.linearVelocity.x,
                    0f,
                    playerRigidbody.linearVelocity.z
                );

                float speed = horizontalVel.magnitude;
                float influence = Mathf.Clamp01(speedToTrailInfluence.Evaluate(speed));

                if (influence > 0.0001f && speed > 0.01f)
                {
                    Vector3 desiredTrailDir = -horizontalVel.normalized;
                    float turnStepRad = maxTrailOrbitSpeed * influence * dt * Mathf.Deg2Rad;

                    horizontalDir = Vector3.RotateTowards(
                        horizontalDir,
                        desiredTrailDir,
                        turnStepRad,
                        float.MaxValue
                    ).normalized;
                }
            }

            // Desired spot: set distance out horizontally + height offset above the ball
            Vector3 desiredPosition =
                playerTransform.position +
                horizontalDir * followDistance +
                Vector3.up * heightOffset;

            float posLerp = 1f - Mathf.Exp(-followElasticity * dt);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, posLerp);

            // Rotate toward the ball so it stays centered on screen
            Vector3 toBall = playerTransform.position - transform.position;
            if (toBall.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(toBall.normalized, Vector3.up);
                float rotLerp = 1f - Mathf.Exp(-aimElasticity * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotLerp);
            }
        }
        private void OnDestroy()
        {
            if (levelState != null)
                levelState.PlayerRespawned -= SnapBehind;
        }

        private void SnapBehind(Vector3 forward)
        {
            if (playerTransform == null) return;

            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;

            transform.position = playerTransform.position - forward * followDistance + Vector3.up * heightOffset;
            transform.rotation = Quaternion.LookRotation(playerTransform.position - transform.position, Vector3.up);
        }
    }
}