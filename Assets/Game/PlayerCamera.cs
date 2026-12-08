using Nova;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>
    /// Modern third-person camera on Cinemachine 3: CinemachineThirdPersonFollow with a shoulder offset, a 2-5 m
    /// distance, pitch limits, light damping and built-in obstacle avoidance. A standalone orbit pivot is rotated by the
    /// right stick (or right-mouse drag) and drives the follow rig, so the player can face anywhere while the camera
    /// orbits freely. Sprinting eases a small FOV kick in and out.
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        [NovaTunable("Camera", 2f, 5f, 0.05f)] public float distance = 3.0f;
        [NovaTunable("Camera", -1f, 1f, 0.01f)] public float shoulderX = 0.45f;
        [NovaTunable("Camera", -1f, 1f, 0.01f)] public float shoulderY = 0.15f;
        [NovaTunable("Camera", -80f, 0f, 0.5f)] public float minPitch = -30f;
        [NovaTunable("Camera", 0f, 80f, 0.5f)] public float maxPitch = 50f;
        [NovaTunable("Camera", -30f, 30f, 0.1f)] public float startPitch = 10f;
        [NovaTunable("Camera", 0.01f, 2f, 0.01f)] public float lookSensitivity = 1f;
        [NovaTunable("Camera")] public bool invertY = false;
        [NovaTunable("Camera", 0f, 1f, 0.01f)] public float damping = 0.12f;
        [NovaTunable("Camera", 30f, 90f, 0.5f)] public float fieldOfView = 55f;
        [NovaTunable("Camera", 0f, 15f, 0.1f)] public float sprintFovKick = 6f;
        [NovaTunable("Camera", 0.01f, 1f, 0.01f)] public float fovEase = 0.16f;
        [NovaTunable("Camera", 0f, 1f, 0.01f)] public float cameraRadius = 0.22f;

        public CinemachineCamera Virtual;
        public Camera Output;

        Transform focus;
        Transform orbit;
        CinemachineThirdPersonFollow follow;
        bool sprinting;
        float yaw;
        float pitch;

        public float Yaw
        {
            get => yaw;
            set => yaw = Mathf.Repeat(value + 180f, 360f) - 180f;
        }

        public float Pitch
        {
            get => pitch;
            set => pitch = Mathf.Clamp(value, minPitch, maxPitch);
        }

        public static PlayerCamera Create(Transform focus)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 220f;
#if UNITY_WEBGL && !UNITY_EDITOR
            cam.allowHDR = false;
            cam.allowMSAA = false;
#endif

            var orbit = new GameObject("Camera Orbit").transform;
            orbit.position = focus != null ? focus.position : Vector3.up * 1.5f;

            var rigGo = new GameObject("Third Person Camera");
            var vcam = rigGo.AddComponent<CinemachineCamera>();
            vcam.Priority = 20;
            vcam.Follow = orbit;
            vcam.Lens.FieldOfView = 55f;
            vcam.Lens.NearClipPlane = 0.1f;
            vcam.Lens.FarClipPlane = 220f;

            var follow = rigGo.AddComponent<CinemachineThirdPersonFollow>();
            follow.ShoulderOffset = new Vector3(0.45f, 0.15f, 0f);
            follow.VerticalArmLength = 0.15f;
            follow.CameraSide = 1f;
            follow.CameraDistance = 3.0f;
            follow.Damping = new Vector3(0.12f, 0.12f, 0.18f);
            follow.AvoidObstacles.Enabled = true;
            follow.AvoidObstacles.CollisionFilter = ~(1 << 2);
            follow.AvoidObstacles.IgnoreTag = "Player";
            follow.AvoidObstacles.CameraRadius = 0.22f;
            follow.AvoidObstacles.DampingIntoCollision = 0.02f;
            follow.AvoidObstacles.DampingFromCollision = 0.25f;

            rigGo.AddComponent<CinemachineImpulseListener>();
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain == null) brain = cam.gameObject.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;

            var pc = rigGo.AddComponent<PlayerCamera>();
            pc.Virtual = vcam;
            pc.Output = cam;
            pc.focus = focus;
            pc.orbit = orbit;
            pc.follow = follow;
            pc.pitch = pc.startPitch;
            pc.Apply();
            return pc;
        }

        public void SetSprinting(bool value) => sprinting = value;

        public void ResetTuning()
        {
            distance = 3.0f;
            shoulderX = 0.45f;
            shoulderY = 0.15f;
            minPitch = -30f;
            maxPitch = 50f;
            startPitch = 10f;
            lookSensitivity = 1f;
            invertY = false;
            damping = 0.12f;
            fieldOfView = 55f;
            sprintFovKick = 6f;
            fovEase = 0.16f;
            cameraRadius = 0.22f;
            yaw = 0f;
            pitch = startPitch;
        }

        void LateUpdate()
        {
            ReadLook();
            if (focus != null) orbit.position = focus.position;
            orbit.rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.rotation = orbit.rotation;
            Apply();
        }

        void ReadLook()
        {
            float dt = Time.unscaledDeltaTime;
            Vector2 look = Vector2.zero;
            var pad = Gamepad.current;
            if (pad != null)
            {
                var stick = pad.rightStick.ReadValue();
                look += new Vector2(stick.x * 190f, stick.y * (invertY ? -110f : 110f)) * lookSensitivity * dt;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                look += new Vector2(mouse.delta.ReadValue().x * 0.12f, mouse.delta.ReadValue().y * (invertY ? 0.12f : -0.12f)) * lookSensitivity;
            Yaw += look.x;
            Pitch -= look.y;
        }

        void Apply()
        {
            if (follow != null)
            {
                follow.ShoulderOffset = new Vector3(shoulderX, shoulderY, 0f);
                follow.CameraDistance = Mathf.Clamp(distance, 2f, 5f);
                follow.Damping = new Vector3(damping, damping, damping * 1.4f);
                follow.AvoidObstacles.CameraRadius = cameraRadius;
            }
            if (Virtual != null)
            {
                float target = fieldOfView + (sprinting ? sprintFovKick : 0f);
                float current = Virtual.Lens.FieldOfView;
                float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, fovEase)));
                Virtual.Lens.FieldOfView = next;
                if (Output != null) Output.fieldOfView = next;
            }
        }
    }
}
