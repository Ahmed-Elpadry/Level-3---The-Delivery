using UnityEngine;
using UnityEngine.InputSystem;

namespace Delivery.Vehicle
{
    public enum TruckCameraMode
    {
        Chase,
        CloseChase,
        Hood,
        Overview
    }

    [RequireComponent(typeof(Camera))]
    public class TruckCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private TruckDrivingController truck;

        [Header("Mode")]
        [SerializeField] private TruckCameraMode currentMode = TruckCameraMode.Chase;

        [Header("Chase Mode (scaled for this truck)")]
        [SerializeField] private Vector3 chaseLookOffset = new Vector3(0f, 0.16f, 0.08f);
        [SerializeField] private float chaseDistance = 1.65f;
        [SerializeField] private float chaseHeight = 0.56f;
        [SerializeField] private float chasePositionSmooth = 10f;
        [SerializeField] private float chaseRotationSmooth = 6f;

        [Header("Close Chase Mode")]
        [SerializeField] private float closeDistance = 1.15f;
        [SerializeField] private float closeHeight = 0.40f;

        [Header("Hood / Cab Mode")]
        [SerializeField] private Vector3 hoodLocalPosition = new Vector3(0f, 0.12f, 0.24f);
        [SerializeField] private Vector3 hoodLookLocalOffset = new Vector3(0f, 0.06f, 2.5f);

        [Header("Overview Mode")]
        [SerializeField] private float overviewHeight = 3.2f;
        [SerializeField] private float overviewBackDistance = 1.8f;

        [Header("Orbit & Zoom")]
        [SerializeField] private float orbitSensitivity = 0.22f;
        [SerializeField] private float minPitch = -5f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float zoomSpeed = 0.12f;
        [SerializeField] private float minZoomDistance = 0.85f;
        [SerializeField] private float maxZoomDistance = 3.2f;
        [SerializeField] private float recenterDelay = 1.5f;
        [SerializeField] private float recenterSpeed = 4.5f;

        [Header("Speed FOV")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxSpeedFovBoost = 10f;
        [SerializeField] private float fovSmooth = 4f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.08f;
        [SerializeField] private float minGroundClearance = 0.08f;

        public TruckCameraMode CurrentMode => currentMode;

        private Camera _cam;
        private float _yaw;
        private float _orbitYawOffset;
        private float _orbitPitch = 12f;
        private float _zoomOffset;
        private float _timeSinceManualOrbit = 10f;
        private Vector3 _smoothedVelocity;
        private Collider[] _targetColliders;
        private bool _initialized;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam.nearClipPlane > 0.05f)
            {
                _cam.nearClipPlane = 0.05f;
            }

            if (target != null && truck == null)
            {
                truck = target.GetComponent<TruckDrivingController>();
            }
            if (truck != null && target == null)
            {
                target = truck.transform;
            }

            CacheTargetColliders();
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void CacheTargetColliders()
        {
            _targetColliders = target != null
                ? target.GetComponentsInChildren<Collider>(true)
                : new Collider[0];
        }

        public void SetTarget(Transform newTarget, TruckDrivingController newTruck = null)
        {
            target = newTarget;
            truck = newTruck != null ? newTruck : (newTarget != null ? newTarget.GetComponent<TruckDrivingController>() : null);
            CacheTargetColliders();
            SnapToTarget();
        }

        public void SetMode(TruckCameraMode mode)
        {
            currentMode = mode;
            _orbitYawOffset = 0f;
        }

        public void CycleMode()
        {
            int next = ((int)currentMode + 1) % System.Enum.GetValues(typeof(TruckCameraMode)).Length;
            SetMode((TruckCameraMode)next);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            _yaw = target.eulerAngles.y;
            _orbitYawOffset = 0f;
            _zoomOffset = 0f;
            _initialized = true;

            ComputeDesiredTransform(out Vector3 pos, out Quaternion rot, true);
            transform.SetPositionAndRotation(pos, rot);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (!_initialized) SnapToTarget();

            HandleInput();
            UpdateCamera(Time.deltaTime);
        }

        private void HandleInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                CycleMode();
            }
            if (pad != null && pad.buttonNorth.wasPressedThisFrame)
            {
                CycleMode();
            }

            // Right-mouse drag orbits freely around the truck
            if (currentMode == TruckCameraMode.Chase || currentMode == TruckCameraMode.CloseChase)
            {
                bool orbiting = false;
                if (mouse != null)
                {
                    if (mouse.rightButton.isPressed)
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        _orbitYawOffset += delta.x * orbitSensitivity;
                        _orbitPitch = Mathf.Clamp(_orbitPitch - delta.y * orbitSensitivity, minPitch, maxPitch);
                        orbiting = delta.sqrMagnitude > 0.01f;
                    }

                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > 0.01f)
                    {
                        _zoomOffset -= Mathf.Sign(scroll) * zoomSpeed;
                        float baseDist = currentMode == TruckCameraMode.CloseChase ? closeDistance : chaseDistance;
                        _zoomOffset = Mathf.Clamp(_zoomOffset, minZoomDistance - baseDist, maxZoomDistance - baseDist);
                    }
                }

                if (pad != null)
                {
                    Vector2 rs = pad.rightStick.ReadValue();
                    if (rs.sqrMagnitude > 0.04f)
                    {
                        _orbitYawOffset += rs.x * 120f * Time.deltaTime;
                        _orbitPitch = Mathf.Clamp(_orbitPitch - rs.y * 80f * Time.deltaTime, minPitch, maxPitch);
                        orbiting = true;
                    }
                }

                if (orbiting)
                {
                    _timeSinceManualOrbit = 0f;
                }
                else
                {
                    _timeSinceManualOrbit += Time.deltaTime;
                    if (_timeSinceManualOrbit > recenterDelay && truck != null && truck.CurrentSpeedMps > 0.2f)
                    {
                        _orbitYawOffset = Mathf.Lerp(_orbitYawOffset, 0f, recenterSpeed * Time.deltaTime);
                        _orbitPitch = Mathf.Lerp(_orbitPitch, 12f, recenterSpeed * 0.5f * Time.deltaTime);
                    }
                }
            }
        }

        private void UpdateCamera(float dt)
        {
            ComputeDesiredTransform(out Vector3 desiredPos, out Quaternion desiredRot, false);

            if (currentMode == TruckCameraMode.Hood)
            {
                // Tight tracking for cab view so it never lags inside the mesh
                transform.position = desiredPos;
                transform.rotation = desiredRot;
            }
            else
            {
                float posLerp = 1f - Mathf.Exp(-chasePositionSmooth * dt);
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    desiredPos,
                    ref _smoothedVelocity,
                    Mathf.Max(0.01f, 1f / Mathf.Max(0.1f, chasePositionSmooth)));
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, posLerp);
            }

            if (_cam != null)
            {
                float speed01 = truck != null ? truck.NormalizedSpeed : 0f;
                float targetFov = currentMode == TruckCameraMode.Overview
                    ? baseFov
                    : baseFov + speed01 * maxSpeedFovBoost;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSmooth * dt));
            }
        }

        private void ComputeDesiredTransform(out Vector3 pos, out Quaternion rot, bool instant)
        {
            if (currentMode == TruckCameraMode.Hood)
            {
                pos = target.TransformPoint(hoodLocalPosition);
                Vector3 lookPt = target.TransformPoint(hoodLookLocalOffset);
                rot = Quaternion.LookRotation((lookPt - pos).normalized, target.up);
                return;
            }

            if (currentMode == TruckCameraMode.Overview)
            {
                Vector3 focus = target.position + Vector3.up * 0.1f;
                Vector3 flatFwd = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
                if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;

                pos = focus - flatFwd * overviewBackDistance + Vector3.up * overviewHeight;
                rot = Quaternion.LookRotation((focus - pos).normalized, Vector3.up);
                return;
            }

            // Chase / CloseChase
            bool lookBack = Keyboard.current != null && Keyboard.current.bKey.isPressed;
            float targetYaw = target.eulerAngles.y + (lookBack ? 180f : 0f);
            float yawRate = instant ? 1000f : chaseRotationSmooth;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-yawRate * Time.deltaTime));

            float baseDist = currentMode == TruckCameraMode.CloseChase ? closeDistance : chaseDistance;
            float baseHeight = currentMode == TruckCameraMode.CloseChase ? closeHeight : chaseHeight;
            float distance = Mathf.Clamp(baseDist + _zoomOffset, minZoomDistance, maxZoomDistance);

            Vector3 pivot = target.position + target.TransformVector(chaseLookOffset);
            Quaternion orbitRot = Quaternion.Euler(_orbitPitch, _yaw + _orbitYawOffset, 0f);
            Vector3 desiredOffset = orbitRot * new Vector3(0f, 0f, -distance);
            desiredOffset.y += baseHeight * 0.35f;

            pos = ResolveCollision(pivot, pivot + desiredOffset);

            // Keep above ground near truck
            float minY = target.position.y - 0.15f + minGroundClearance;
            if (Physics.Raycast(new Vector3(pos.x, pos.y + 1f, pos.z), Vector3.down, out RaycastHit groundHit, 3f, collisionMask, QueryTriggerInteraction.Ignore)
                && !IsTargetCollider(groundHit.collider))
            {
                minY = Mathf.Max(minY, groundHit.point.y + minGroundClearance);
            }
            if (pos.y < minY) pos.y = minY;

            rot = Quaternion.LookRotation((pivot - pos).normalized, Vector3.up);
        }

        private Vector3 ResolveCollision(Vector3 pivot, Vector3 desiredPos)
        {
            Vector3 toCam = desiredPos - pivot;
            float dist = toCam.magnitude;
            if (dist < 0.01f) return desiredPos;

            Vector3 dir = toCam / dist;
            RaycastHit[] hits = Physics.SphereCastAll(
                pivot,
                collisionRadius,
                dir,
                dist,
                collisionMask,
                QueryTriggerInteraction.Ignore);

            float closestDist = dist;
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (IsTargetCollider(hit.collider)) continue;
                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                }
            }

            if (closestDist < dist)
            {
                return pivot + dir * Mathf.Max(0.25f, closestDist - 0.03f);
            }
            return desiredPos;
        }

        private bool IsTargetCollider(Collider col)
        {
            if (_targetColliders == null) return false;
            for (int i = 0; i < _targetColliders.Length; i++)
            {
                if (_targetColliders[i] == col) return true;
            }
            return false;
        }
    }
}
