using System;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace Catnight
{
    public sealed class CoastWalker : MonoBehaviour
    {
        public const float WalkingSpeed = 1.65f;
        public const float RunningSpeed = 5.8f;
        public const float CrouchingSpeed = .78f;
        private const int CameraIgnoredLayer = 2;
        private const int WorldMask = ~(1 << CameraIgnoredLayer);
        private const float StandingHeight = 1.84f;
        private const float CrouchedHeight = 1.12f;
        private static readonly string[] ClipNames = { "Idle", "Walk", "Run", "CrouchIdle", "CrouchWalk" };
        private static readonly float[] Strides = { 0f, 1.2414f, 3.0625f, 0f, .7059f };

        private CharacterController controller;
        private Transform body, view;
        private Vector3 horizontalVelocity;
        private float verticalVelocity, yaw, pitch = 11;
        private Vector3 lastSafe;
        private PlayableGraph animations;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[ClipNames.Length];
        private readonly float[] durations = new float[ClipNames.Length];
        public bool IsCrouching { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool ReadInput { get; set; } = true;

        public void Initialize(Camera camera, Vector3 start, float startingYaw)
        {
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
            var model = Instantiate(prefab, body, false);
            var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SetupAnimation(animator);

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
            var virtualCamera = rig.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = view;
            virtualCamera.Lens.FieldOfView = 58f;
            var follow = rig.AddComponent<CinemachineThirdPersonFollow>();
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

        private void SetupAnimation(Animator animator)
        {
            animations = PlayableGraph.Create("Catnight knight gait");
            animations.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(animations, clips.Length);
            var output = AnimationPlayableOutput.Create(animations, "Knight pose", animator);
            output.SetSourcePlayable(mixer);
            for (int i = 0; i < ClipNames.Length; i++)
            {
                string name = "Knight_" + ClipNames[i];
                var clip = Resources.LoadAll<AnimationClip>("Generated/Heroes/Knight/" + name)
                    .FirstOrDefault(x => !x.name.StartsWith("__preview__", StringComparison.Ordinal));
                if (clip == null) throw new InvalidOperationException("Unity could not load " + name);
                durations[i] = clip.length;
                clips[i] = AnimationClipPlayable.Create(animations, clip);
                clips[i].SetApplyFootIK(false);
                animations.Connect(clips[i], 0, mixer, i);
                mixer.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            animations.Play();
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
            Step(input, sprint, crouch, Time.deltaTime);
        }

        public void Step(Vector3 input, bool sprint, bool crouch, float elapsed)
        {
            float dt = Mathf.Clamp(elapsed, 0f, .10f);
            if (dt <= 0) return;
            if (crouch || (IsCrouching && !CanStand())) SetHeight(CrouchedHeight);
            else SetHeight(StandingHeight);
            float speed = IsCrouching ? CrouchingSpeed : sprint ? RunningSpeed : WalkingSpeed;
            Vector3 desired = Vector3.ClampMagnitude(input, 1) * speed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, (desired.sqrMagnitude > 0 ? 16f : 20f) * dt);
            if (desired.sqrMagnitude > .015f)
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(desired), 650f * dt);
            Vector3 previous = transform.position;
            verticalVelocity = controller.isGrounded ? -2f : Mathf.Max(-25f, verticalVelocity - 21f * dt);
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
            Vector3 delta = transform.position - previous;
            float actualSpeed = new Vector2(delta.x, delta.z).magnitude / dt;
            bool moving = actualSpeed > .13f;
            int active = IsCrouching ? moving ? 4 : 3 : moving ? sprint ? 2 : 1 : 0;
            BlendPose(active, actualSpeed, dt);
            Vector3 cameraHeight = Vector3.up * (IsCrouching ? 1.02f : 1.53f);
            view.localPosition = Vector3.Lerp(view.localPosition, cameraHeight, 1 - Mathf.Exp(-13 * dt));
            if (controller.isGrounded && transform.position.y > -.25f) lastSafe = transform.position;
            if (transform.position.y < -1.15f) ResetPosition(lastSafe);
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

        /// <summary>Turns the knight and the follow camera to a heading (degrees) and camera pitch.</summary>
        public void Face(float heading, float cameraPitch)
        {
            yaw = Mathf.Repeat(heading, 360);
            pitch = Mathf.Clamp(cameraPitch, -28f, 63f);
            body.rotation = Quaternion.Euler(0, yaw, 0);
            view.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        public void ResetPosition(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = -2f;
            lastSafe = position;
        }

        private void BlendPose(int active, float actualSpeed, float dt)
        {
            if (!animations.IsValid()) return;
            float blend = 1 - Mathf.Exp(-16f * dt);
            for (int i = 0; i < clips.Length; i++)
            {
                mixer.SetInputWeight(i, Mathf.Lerp(mixer.GetInputWeight(i), i == active ? 1 : 0, blend));
                if (i == active && Strides[i] > 0)
                    clips[i].SetSpeed(Mathf.Clamp(actualSpeed * durations[i] / Strides[i], .15f, 1.55f));
            }
        }

        private void OnDestroy()
        {
            if (animations.IsValid()) animations.Destroy();
        }
    }
}
