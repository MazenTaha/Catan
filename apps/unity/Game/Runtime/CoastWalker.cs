using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Catnight
{
    public sealed class CoastWalker : MonoBehaviour
    {
        public const float WalkingSpeed = 1.65f;
        public const float RunningSpeed = 5.8f;
        public const float CrouchingSpeed = .78f;
        internal const float RidingSpeed = 2.4f;
        internal const float GallopingSpeed = 7.4f;
        private const int CameraIgnoredLayer = 2;
        private const int WorldMask = ~(1 << CameraIgnoredLayer);
        private const float StandingHeight = 1.84f;
        private const float CrouchedHeight = 1.12f;
        private static readonly string[] ClipNames =
            { "Idle", "Walk", "Run", "CrouchIdle", "CrouchWalk", "RideIdle", "RideWalk", "RideGallop" };

        private CharacterController controller;
        private CinemachineCamera followCamera;
        private CinemachineThirdPersonFollow follow;
        private Transform body, view, modelRoot, hips, gripLeft, gripRight;
        private Vector3 horizontalVelocity;
        private float verticalVelocity, yaw, pitch = 11;
        private Vector3 lastSafe;
        private CoastGait gait;
        private CoastHorse horse;
        private CoastHorse[] availableHorses;
        internal CoastSound Sound { get; set; }
        internal bool IsMounted => horse != null && horse.Mounted;
        internal bool CanMount => !IsMounted && NearestHorse() != null;
        internal bool CanDismount => IsGrounded && horizontalVelocity.sqrMagnitude <= 2.25f;
        internal float SaddleGap => Vector3.Distance(hips.position, horse.Seat.position);
        public bool IsCrouching { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool ReadInput { get; set; } = true;

        internal void Initialize(Camera camera, Vector3 start, float startingYaw, CoastHorse[] mounts)
        {
            availableHorses = mounts;
            transform.position = lastSafe = start;
            gameObject.layer = CameraIgnoredLayer;
            controller = gameObject.AddComponent<CharacterController>();
            controller.radius = .29f;
            controller.skinWidth = .035f;
            controller.slopeLimit = 44f;
            controller.stepOffset = .29f;
            controller.minMoveDistance = 0;
            SetHeight(StandingHeight);

            body = new GameObject("Knight facing").transform;
            body.SetParent(transform, false);
            var prefab = Resources.Load<GameObject>("Generated/Heroes/Knight/Knight");
            if (prefab == null) throw new InvalidOperationException("Stage the knight models before opening the walking view.");
            modelRoot = new GameObject("Knight saddle offset").transform;
            modelRoot.SetParent(body, false);
            var model = Instantiate(prefab, modelRoot, false);
            gait = new CoastGait(model, "Knight", ClipNames);
            hips = CoastHorse.Bone(model, "Hips");
            gripLeft = CoastHorse.Bone(model, "GripL");
            gripRight = CoastHorse.Bone(model, "GripR");

            view = new GameObject("Orbit target").transform;
            view.SetParent(transform, false);
            view.localPosition = Vector3.up * 1.53f;
            yaw = startingYaw;
            body.rotation = Quaternion.Euler(0, yaw, 0);
            view.rotation = Quaternion.Euler(pitch, yaw, 0);

            var brain = camera.gameObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            var rig = new GameObject("Coastal follow camera");
            rig.transform.SetParent(camera.transform.parent, false);
            followCamera = rig.AddComponent<CinemachineCamera>();
            followCamera.Follow = view;
            followCamera.Lens.FieldOfView = 58f;
            follow = rig.AddComponent<CinemachineThirdPersonFollow>();
            follow.Damping = new Vector3(.08f, .13f, .11f);
            follow.ShoulderOffset = new Vector3(.63f, .13f, 0);
            follow.VerticalArmLength = .14f;
            follow.CameraDistance = 4.4f;
            follow.CameraSide = 1;
            follow.AvoidObstacles = new CinemachineThirdPersonFollow.ObstacleSettings
            {
                Enabled = true, CameraRadius = .20f, CollisionFilter = WorldMask, IgnoreTag = string.Empty,
                DampingIntoCollision = .03f, DampingFromCollision = .32f
            };
        }

        private void Update()
        {
            if (!ReadInput || controller == null) return;
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null)
            {
                horizontalVelocity = Vector3.zero;
                Step(Vector3.zero, false, IsCrouching, Time.deltaTime);
                return;
            }
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw = Mathf.Repeat(yaw + delta.x * .13f, 360);
                pitch = Mathf.Clamp(pitch - delta.y * .11f, -28f, 63f);
            }
            view.rotation = Quaternion.Euler(pitch, yaw, 0);
            float forward = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            float right = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            Vector3 input = Quaternion.Euler(0, yaw, 0) * new Vector3(right, 0, forward);
            bool crouch = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed || keyboard.cKey.isPressed;
            bool sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (keyboard.eKey.wasPressedThisFrame) ToggleMount();
            Step(input, sprint, crouch, Time.deltaTime);
        }

        public void Step(Vector3 input, bool sprint, bool crouch, float elapsed)
        {
            float dt = Mathf.Clamp(elapsed, 0f, .10f);
            if (dt <= 0) return;
            bool mounted = IsMounted;
            if (!mounted)
                SetHeight(crouch || (IsCrouching && !CanStand()) ? CrouchedHeight : StandingHeight);
            float speed = mounted ? (sprint ? GallopingSpeed : RidingSpeed)
                : IsCrouching ? CrouchingSpeed : sprint ? RunningSpeed : WalkingSpeed;
            Vector3 desired = Vector3.ClampMagnitude(input, 1) * speed;
            if (mounted && desired.sqrMagnitude > .015f)
            {
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(desired), 230f * dt);
                desired = body.forward * (desired.magnitude * Mathf.Max(.1f, Vector3.Dot(body.forward, desired.normalized)));
            }
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired,
                (mounted ? 9f : desired.sqrMagnitude > 0 ? 16f : 20f) * dt);
            if (!mounted && desired.sqrMagnitude > .015f)
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(desired), 650f * dt);
            Vector3 previous = transform.position;
            verticalVelocity = controller.isGrounded ? -2f : Mathf.Max(-25f, verticalVelocity - 21f * dt);
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
            Vector3 delta = transform.position - previous;
            float actualSpeed = new Vector2(delta.x, delta.z).magnitude / dt;
            bool moving = actualSpeed > .13f;
            if (mounted)
            {
                int horseGait = !moving ? 0 : actualSpeed > 3.6f ? 2 : 1;
                // Match clip playback to the Blender stance distance and duration.
                float clipSpeed = moving ? Mathf.Clamp(actualSpeed / (horseGait == 2 ? 5.77f : 1.45f), .20f, 1.70f) : 1;
                gait.Pose(5 + horseGait, clipSpeed, dt);
                horse.Advance(transform.position, body.rotation, horseGait, clipSpeed, dt, WorldMask);
                SitInSaddle();
            }
            else
            {
                int active = !moving ? (IsCrouching ? 3 : 0) : IsCrouching ? 4 : actualSpeed > 3f ? 2 : 1;
                float clipSpeed = moving ? Mathf.Clamp(actualSpeed / (active == 4 ? .706f : active == 2 ? 5.93f : 1.66f), .15f, 1.55f) : 1;
                gait.Pose(active, clipSpeed, dt);
            }
            if (controller.isGrounded && moving && !IsCrouching) Sound?.Step(actualSpeed * dt, mounted);
            Vector3 cameraHeight = Vector3.up * (mounted ? 2.32f : IsCrouching ? 1.02f : 1.53f);
            view.localPosition = Vector3.Lerp(view.localPosition, cameraHeight, 1 - Mathf.Exp(-13 * dt));
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, mounted ? 5.9f : 4.4f, 1 - Mathf.Exp(-7 * dt));
            if (controller.isGrounded && transform.position.y > -.25f) lastSafe = transform.position;
            if (transform.position.y < -1.15f) ResetPosition(lastSafe);
        }

        private void SitInSaddle()
        {
            modelRoot.position += horse.Seat.position - hips.position;
            horse.PoseReins(gripLeft.position, gripRight.position);
        }

        private CoastHorse NearestHorse()
        {
            CoastHorse nearest = null;
            float best = 6.25f;
            foreach (var candidate in availableHorses)
            {
                float distance = (transform.position - candidate.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = candidate;
                best = distance;
            }
            return nearest;
        }

        internal bool ToggleMount()
        {
            if (IsMounted)
            {
                if (!CanDismount) return false;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 candidate = transform.position + body.right * (side * 1.28f);
                    if (!Physics.Raycast(candidate + Vector3.up, Vector3.down, out var floor, 1.65f, WorldMask) ||
                        floor.normal.y < .77f || floor.point.y < -.21f) continue;
                    Vector3 foot = floor.point + Vector3.up * .045f;
                    if (Physics.CheckCapsule(foot + Vector3.up * .32f, foot + Vector3.up * 1.50f, .29f, WorldMask,
                        QueryTriggerInteraction.Ignore)) continue;
                    horse.SetMounted(false);
                    controller.radius = .29f;
                    controller.stepOffset = .29f;
                    SetHeight(StandingHeight);
                    modelRoot.localPosition = Vector3.zero;
                    gait.Pose(0, 1, 0, true);
                    ResetPosition(foot);
                    return true;
                }
                return false;
            }
            if (!IsGrounded || IsCrouching) return false;
            horse = NearestHorse();
            if (horse == null) return false;
            Vector3 spot = horse.transform.position;
            horse.SetMounted(true);
            if (Physics.CheckCapsule(spot + Vector3.up * .76f, spot + Vector3.up * 2.18f, .64f,
                WorldMask, QueryTriggerInteraction.Ignore))
            {
                horse.SetMounted(false);
                return false;
            }
            controller.radius = .66f;
            controller.stepOffset = .38f;
            SetHeight(2.82f);
            body.rotation = horse.transform.rotation;
            ResetPosition(spot + Vector3.up * .035f);
            gait.Pose(5, 1, 0, true);
            SitInSaddle();
            return true;
        }

        internal void LookToward(float compass, float angle)
        {
            yaw = compass;
            pitch = angle;
            view.rotation = Quaternion.Euler(pitch, yaw, 0);
            followCamera.PreviousStateIsValid = false;
        }

        private bool CanStand()
        {
            float radius = controller.radius - .025f;
            Vector3 lower = transform.position + Vector3.up * (CrouchedHeight - radius);
            Vector3 upper = transform.position + Vector3.up * (StandingHeight - radius);
            return !Physics.CheckCapsule(lower, upper, radius, WorldMask, QueryTriggerInteraction.Ignore);
        }

        private void SetHeight(float height)
        {
            IsCrouching = height == CrouchedHeight;
            if (Mathf.Approximately(controller.height, height) && Mathf.Approximately(controller.center.y, height / 2)) return;
            controller.height = height;
            controller.center = Vector3.up * (height / 2);
        }

        public void ResetPosition(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = -2f;
            lastSafe = position;
            followCamera.PreviousStateIsValid = false;
            if (IsMounted)
            {
                horse.Advance(position, body.rotation, 0, 1, 0, WorldMask);
                SitInSaddle();
            }
        }

        private void OnDestroy() => gait?.Dispose();
    }
}
