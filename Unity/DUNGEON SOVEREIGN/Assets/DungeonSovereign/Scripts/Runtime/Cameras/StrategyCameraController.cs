using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonSovereign.Cameras
{
    /// <summary>One named view (strategic, tactical, close). Ranges are working values awaiting owner approval.</summary>
    [Serializable]
    public struct CameraView
    {
        public string name;
        public float distance;
        public float pitch;
        public float fieldOfView;
    }

    /// <summary>
    /// 2.5D gameplay camera: orbit around a ground pivot with full 360° yaw, clamped pitch, smooth zoom, panning
    /// relative to yaw, reset, and a terrain guard so the camera never dips under the ground.
    /// Controls: WASD / arrows pan, Q/E yaw, R/F pitch, mouse wheel zoom, right mouse drag orbit,
    /// middle mouse drag pan, Home reset, 1/2/3 strategic/tactical/close.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StrategyCameraController : MonoBehaviour
    {
        [Header("State")]
        public Vector3 pivot = Vector3.zero;
        [Range(0f, 360f)] public float yaw = 215f;
        public float pitch = 50f;
        public float distance = 14f;

        [Header("Limits")]
        public float minPitch = 12f;
        public float maxPitch = 85f;
        public float minDistance = 1.6f;
        [Tooltip("U08: monumental halls (30-120 m) need a far strategic view; scenes may lower it.")]
        public float maxDistance = 180f;
        [Tooltip("Pivot height above the ground the camera orbits (chest height reads characters best up close).")]
        public float pivotHeight = 1.1f;
        [Tooltip("Minimum clearance between the camera and the ground below it.")]
        public float groundClearance = 0.6f;
        public LayerMask groundMask = ~0;
        public Bounds panBounds = new Bounds(Vector3.zero, new Vector3(400f, 0f, 400f));

        [Header("Speed")]
        public float panSpeed = 1.1f;          // fraction of distance per second
        public float yawSpeed = 120f;          // degrees per second (keys)
        public float pitchSpeed = 60f;
        public float mouseOrbit = 0.25f;       // degrees per pixel
        public float zoomStep = 0.12f;         // fraction of distance per wheel notch
        public float smoothTime = 0.12f;

        [Header("Views")]
        public CameraView[] views =
        {
            new CameraView { name = "Strategiczny", distance = 34f, pitch = 58f, fieldOfView = 38f },
            new CameraView { name = "Taktyczny", distance = 13f, pitch = 42f, fieldOfView = 38f },
            new CameraView { name = "Bliski", distance = 3.4f, pitch = 14f, fieldOfView = 34f },
        };

        public bool inputEnabled = true;
        public string CurrentView { get; private set; } = "";

        Camera cam;
        Vector3 homePivot;
        float homeYaw, homePitch, homeDistance, homeFov;
        Vector3 smoothPivot, pivotVelocity;
        float smoothYaw, smoothPitch, smoothDistance, yawVel, pitchVel, distVel, fovVel;
        float targetFov;

        void Awake()
        {
            cam = GetComponent<Camera>();
            homePivot = pivot; homeYaw = yaw; homePitch = pitch; homeDistance = distance; homeFov = cam.fieldOfView;
            targetFov = cam.fieldOfView;
            SnapNow();
        }

        /// <summary>Reset to the state the camera started with.</summary>
        public void ResetView()
        {
            pivot = homePivot; yaw = homeYaw; pitch = homePitch; distance = homeDistance; targetFov = homeFov;
            CurrentView = "";
        }

        public void SetView(int index)
        {
            if (index < 0 || index >= views.Length) return;
            var v = views[index];
            distance = v.distance; pitch = v.pitch; targetFov = v.fieldOfView;
            CurrentView = v.name;
            Clamp();
        }

        /// <summary>Jump without smoothing (captures, tests).</summary>
        public void SnapNow()
        {
            Clamp();
            smoothPivot = pivot; smoothYaw = yaw; smoothPitch = pitch; smoothDistance = distance;
            if (cam != null) cam.fieldOfView = targetFov;
            Place(smoothPivot, smoothYaw, smoothPitch, smoothDistance);
        }

        void Update()
        {
            if (inputEnabled) ReadInput(Time.unscaledDeltaTime);
            Clamp();
            float dt = Time.unscaledDeltaTime;
            smoothPivot = Vector3.SmoothDamp(smoothPivot, pivot, ref pivotVelocity, smoothTime, Mathf.Infinity, dt);
            smoothYaw = Mathf.SmoothDampAngle(smoothYaw, yaw, ref yawVel, smoothTime, Mathf.Infinity, dt);
            smoothPitch = Mathf.SmoothDamp(smoothPitch, pitch, ref pitchVel, smoothTime, Mathf.Infinity, dt);
            smoothDistance = Mathf.SmoothDamp(smoothDistance, distance, ref distVel, smoothTime, Mathf.Infinity, dt);
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFov, ref fovVel, smoothTime, Mathf.Infinity, dt);
            Place(smoothPivot, smoothYaw, smoothPitch, smoothDistance);
        }

        void Clamp()
        {
            yaw = Mathf.Repeat(yaw, 360f);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            pivot.x = Mathf.Clamp(pivot.x, panBounds.min.x, panBounds.max.x);
            pivot.z = Mathf.Clamp(pivot.z, panBounds.min.z, panBounds.max.z);
            pivot.y = GroundHeight(pivot) + pivotHeight;
        }

        void Place(Vector3 at, float y, float p, float d)
        {
            var rotation = Quaternion.Euler(p, y, 0f);
            var position = at - rotation * Vector3.forward * d;
            float floor = GroundHeight(position) + groundClearance;
            if (position.y < floor) position.y = floor;   // terrain guard
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(at - position, Vector3.up));
            float far = d * 3f + 250f;   // keep distant architecture visible at any zoom
            if (cam != null && cam.farClipPlane < far) cam.farClipPlane = far;
        }

        float GroundHeight(Vector3 p)
        {
            return Physics.Raycast(new Vector3(p.x, p.y + 500f, p.z), Vector3.down, out var hit, 1000f, groundMask,
                                   QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
        }

        void ReadInput(float dt)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                if (kb.qKey.isPressed) yaw -= yawSpeed * dt;
                if (kb.eKey.isPressed) yaw += yawSpeed * dt;
                if (kb.rKey.isPressed) pitch += pitchSpeed * dt;
                if (kb.fKey.isPressed) pitch -= pitchSpeed * dt;
                if (kb.homeKey.wasPressedThisFrame) ResetView();
                if (kb.digit1Key.wasPressedThisFrame) SetView(0);
                if (kb.digit2Key.wasPressedThisFrame) SetView(1);
                if (kb.digit3Key.wasPressedThisFrame) SetView(2);
            }
            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed) { yaw += delta.x * mouseOrbit; pitch -= delta.y * mouseOrbit; }
                if (mouse.middleButton.isPressed) move += -delta * 0.08f;
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) distance *= 1f - Mathf.Sign(wheel) * zoomStep;
            }
            Pan(move, dt);
#endif
        }

        /// <summary>Pan in the ground plane relative to the current yaw (x = right, y = forward).</summary>
        public void Pan(Vector2 input, float dt)
        {
            if (input == Vector2.zero) return;
            var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            pivot += (right * input.x + forward * input.y) * (panSpeed * distance * dt);
        }
    }
}
