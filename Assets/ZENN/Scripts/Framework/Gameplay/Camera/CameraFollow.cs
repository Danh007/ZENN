/*
 * CameraFollow: orbits the active ball on a boom arm.
 * - Swipes rotate the boom and keep spinning briefly after release.
 * - After a swipe, movement input gradually hands the boom back to the ball's trajectory.
 * - Snaps into place on level start and respawn.
 */
using UnityEngine;
using ZENN.Core;
using ZENN.Systems;

namespace ZENN.Gameplay
{
    public class CameraFollow : MonoBehaviour
    {
        //=============================================================================================
        // Class Variables
        //=============================================================================================
        //---------------------------Inspector Configuration------------------------------
        [Header("Boom Arm")]
        [Min(0.1f)]
        [SerializeField] private float followDistance = 8f;
        [SerializeField] private float heightOffset = 3f;
        [Min(0.01f)]
        [SerializeField] private float followElasticity = 6f;
        [Min(0.01f)]
        [SerializeField] private float aimElasticity = 10f;

        [Header("Trajectory Orbit")]
        [Tooltip("X = ball speed. Y = how strongly the camera wants to sit behind it.")]
        [SerializeField] private AnimationCurve speedToTrailInfluence = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(3f, 0.15f),
            new Keyframe(12f, 0.85f),
            new Keyframe(20f, 1f)
        );
        [Min(0f)]
        [SerializeField] private float maxTrailOrbitSpeed = 120f;

        [Header("Swipe")]
        [Tooltip("Degrees turned by a swipe across the full screen width.")]
        [SerializeField] private float swipeDegrees = 240f;
        [Tooltip("How quickly a flick slows down (higher = stops sooner).")]
        [Min(0.1f)]
        [SerializeField] private float inertiaDamping = 4f;
        [Tooltip("Seconds of movement before trajectory control is fully back.")]
        [Min(0.01f)]
        [SerializeField] private float recoveryTime = 1f;

        //---------------------------Runtime State-------------------------------
        private PlayerController controller;
        private LevelStateManager levelState;
        private ICameraInputProvider swipe;

        private SphereBody body;
        private Rigidbody bodyRigidbody;

        private Vector3 followPoint;
        private Vector3 aimPoint;
        private float yaw;
        private float yawVelocity;
        private float trajectoryInfluence = 1f;
        private bool needsSnap = true;

        //=============================================================================================
        // Unity Lifecycle Methods
        //=============================================================================================
        private void Start()
        {
            yaw = transform.eulerAngles.y;
            swipe = FindAnyObjectByType<MobileCameraInput>();

            controller = FindAnyObjectByType<PlayerController>();
            if (controller != null)
            {
                controller.OnActiveBodyChanged += SetTarget;
                // It may have possessed a ball before we subscribed
                SetTarget(controller.ActiveBody);
            }

            levelState = LevelStateManager.Current;
            if (levelState != null)
                levelState.PlayerRespawned += SnapBehind;
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnActiveBodyChanged -= SetTarget;

            if (levelState != null)
                levelState.PlayerRespawned -= SnapBehind;
        }

        // LateUpdate: after swipe input is read and the ball has been drawn in its new spot
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (body == null || dt <= 0f) return;

            ApplySwipe(dt);
            ApplyTrajectory(dt);
            PlaceCamera(dt);
        }

        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Target-------------------------------
        private void SetTarget(SphereBody newBody)
        {
            body = newBody;
            bodyRigidbody = body != null ? body.GetComponent<Rigidbody>() : null;
        }

        private void SnapBehind(Vector3 forward)
        {
            yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            yawVelocity = 0f;
            trajectoryInfluence = 1f;
            needsSnap = true;
        }

        //---------------------------Rotation-------------------------------
        private void ApplySwipe(float dt)
        {
            if (swipe == null) return;

            float swiped = swipe.InputVector.x * swipeDegrees;
            yaw += swiped;

            if (swipe.IsDragging)
            {
                // Smoothed, so a finger that stops before lifting leaves no spin
                yawVelocity = Mathf.Lerp(yawVelocity, swiped / dt, 1f - Mathf.Exp(-30f * dt));
                trajectoryInfluence = 0f;
            }
            else
            {
                yaw += yawVelocity * dt;
                yawVelocity *= Mathf.Exp(-inertiaDamping * dt);
            }
        }

        private void ApplyTrajectory(float dt)
        {
            // Right after a snap, the camera hasn't been placed yet
            if (needsSnap || (swipe != null && swipe.IsDragging)) return;

            if (body.HasMoveInput)
            {
                trajectoryInfluence = Mathf.MoveTowards(trajectoryInfluence, 1f, dt / recoveryTime);
            }

            // Leash: the lagging camera gets dragged around behind the ball
            Vector3 toBall = body.transform.position - transform.position;
            float leashYaw = Mathf.Atan2(toBall.x, toBall.z) * Mathf.Rad2Deg;
            float leashStep = Mathf.Clamp01(dt / Time.fixedDeltaTime);
            yaw = Mathf.LerpAngle(yaw, leashYaw, trajectoryInfluence * leashStep);

            // Extra speed-based swing toward the direction of travel
            Vector3 velocity = Vector3.ProjectOnPlane(bodyRigidbody.linearVelocity, Vector3.up);
            float speed = velocity.magnitude;
            if (speed <= 0.01f) return;

            float behindYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
            float strength = Mathf.Clamp01(speedToTrailInfluence.Evaluate(speed)) * trajectoryInfluence;
            yaw = Mathf.MoveTowardsAngle(yaw, behindYaw, maxTrailOrbitSpeed * strength * dt);
        }

        //---------------------------Placement-------------------------------
        private void PlaceCamera(float dt)
        {
            Vector3 target = body.transform.position;

            if (needsSnap)
            {
                followPoint = aimPoint = target;
                needsSnap = false;
            }

            followPoint = Vector3.Lerp(followPoint, target, 1f - Mathf.Exp(-followElasticity * dt));
            aimPoint = Vector3.Lerp(aimPoint, target, 1f - Mathf.Exp(-aimElasticity * dt));

            Vector3 boom = Quaternion.Euler(0f, yaw, 0f) * Vector3.back * followDistance;
            transform.position = followPoint + boom + Vector3.up * heightOffset;
            transform.rotation = Quaternion.LookRotation(aimPoint - transform.position, Vector3.up);
        }
    }
}