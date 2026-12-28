using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Delivery.Vehicle
{
    public enum DriveType
    {
        AllWheelDrive,
        RearWheelDrive,
        FrontWheelDrive
    }

    [RequireComponent(typeof(Rigidbody))]
    public class TruckDrivingController : MonoBehaviour
    {
        [Serializable]
        public class WheelSetup
        {
            public string label;
            public WheelCollider collider;
            public Transform visual;
            public bool steerable;
            public bool driven;

            [NonSerialized] public Quaternion restLocalRotation;
            [NonSerialized] public float spinAngle;
            [NonSerialized] public float baseSidewaysStiffness;
        }

        [Header("Wheels")]
        [SerializeField] private WheelSetup frontLeft = new WheelSetup { label = "FL", steerable = true, driven = true };
        [SerializeField] private WheelSetup frontRight = new WheelSetup { label = "FR", steerable = true, driven = true };
        [SerializeField] private WheelSetup rearLeft = new WheelSetup { label = "RL", steerable = false, driven = true };
        [SerializeField] private WheelSetup rearRight = new WheelSetup { label = "RR", steerable = false, driven = true };

        [Header("Drivetrain & Speed (scaled for this truck)")]
        [SerializeField] private DriveType driveType = DriveType.AllWheelDrive;
        [SerializeField] private float motorTorque = 36f;
        [SerializeField] private float reverseTorque = 24f;
        [SerializeField] private float brakeTorque = 75f;
        [SerializeField] private float handbrakeTorque = 140f;
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 2.2f;
        [SerializeField] private bool enableBoost = true;
        [SerializeField] private float boostMultiplier = 1.35f;

        [Header("Steering")]
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private float minHighSpeedSteerAngle = 14f;
        [SerializeField] private float steerResponseSpeed = 8f;
        [SerializeField] private float steerReturnSpeed = 12f;

        [Header("Stability & Suspension Feel")]
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.14f, 0.04f);
        [SerializeField] private float frontAntiRollForce = 220f;
        [SerializeField] private float rearAntiRollForce = 260f;
        [SerializeField] private float downforce = 18f;
        [SerializeField] private float idleDragBrakeTorque = 18f;
        [SerializeField] private float handbrakeRearStiffnessFactor = 0.55f;

        [Header("Reset")]
        [SerializeField] private float resetHeightOffset = 0.35f;

        // Public telemetry for cameras, audio, and UI
        public float ForwardSpeedMps { get; private set; }
        public float CurrentSpeedMps { get; private set; }
        public float CurrentSpeedKmh => CurrentSpeedMps * 3.6f;
        public float NormalizedSpeed => Mathf.Clamp01(CurrentSpeedMps / Mathf.Max(0.1f, maxForwardSpeed));
        public float SteerNormalized { get; private set; }
        public float ThrottleInput { get; private set; }
        public bool IsBraking { get; private set; }
        public bool IsReversing { get; private set; }
        public bool IsHandbraking { get; private set; }
        public bool IsBoosting { get; private set; }
        public Rigidbody Body => _rb;

        private Rigidbody _rb;
        private WheelSetup[] _wheels;
        private float _currentSteerAngle;
        private float _rawThrottle;
        private float _rawSteer;
        private bool _rawHandbrake;
        private bool _rawBoost;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.centerOfMass = centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;

            _wheels = new[] { frontLeft, frontRight, rearLeft, rearRight };

            foreach (var w in _wheels)
            {
                if (w.collider != null)
                {
                    w.baseSidewaysStiffness = w.collider.sidewaysFriction.stiffness;
                }
                if (w.visual != null)
                {
                    // Capture each visual wheel's rest rotation in the truck root's local space
                    // so quirky imported FBX rotations still steer and spin correctly.
                    w.restLocalRotation = Quaternion.Inverse(transform.rotation) * w.visual.rotation;
                }
            }

            ApplyDriveType();
        }

        private void OnValidate()
        {
            ApplyDriveType();
        }

        private void ApplyDriveType()
        {
            bool frontDriven = driveType == DriveType.AllWheelDrive || driveType == DriveType.FrontWheelDrive;
            bool rearDriven = driveType == DriveType.AllWheelDrive || driveType == DriveType.RearWheelDrive;
            frontLeft.driven = frontDriven;
            frontRight.driven = frontDriven;
            rearLeft.driven = rearDriven;
            rearRight.driven = rearDriven;
        }

        private void Update()
        {
            ReadInput();
            UpdateWheelVisuals();
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            Vector3 velocity = _rb.linearVelocity;
            CurrentSpeedMps = velocity.magnitude;
            ForwardSpeedMps = Vector3.Dot(velocity, transform.forward);

            ApplySteering();
            ApplyDriveAndBrakes();
            ApplyAntiRoll(frontLeft.collider, frontRight.collider, frontAntiRollForce);
            ApplyAntiRoll(rearLeft.collider, rearRight.collider, rearAntiRollForce);
            ApplyDownforce();
        }

        private void ReadInput()
        {
            float throttle = 0f;
            float steer = 0f;
            bool handbrake = false;
            bool boost = false;
            bool resetPressed = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                handbrake = kb.spaceKey.isPressed;
                boost = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                resetPressed = kb.rKey.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                float padSteer = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(padSteer) > Mathf.Abs(steer))
                    steer = padSteer;

                float rt = pad.rightTrigger.ReadValue();
                float lt = pad.leftTrigger.ReadValue();
                float padThrottle = rt - lt;
                if (Mathf.Abs(padThrottle) > Mathf.Abs(throttle))
                    throttle = padThrottle;

                if (pad.buttonSouth.isPressed) handbrake = true;
                if (pad.leftShoulder.isPressed) boost = true;
                if (pad.selectButton.wasPressedThisFrame) resetPressed = true;
            }

            _rawThrottle = Mathf.Clamp(throttle, -1f, 1f);
            _rawSteer = Mathf.Clamp(steer, -1f, 1f);
            _rawHandbrake = handbrake;
            _rawBoost = enableBoost && boost;

            ThrottleInput = _rawThrottle;
            IsHandbraking = _rawHandbrake;
            IsBoosting = _rawBoost && Mathf.Abs(_rawThrottle) > 0.1f;

            if (resetPressed)
            {
                ResetTruck();
            }
        }

        private void ApplySteering()
        {
            float speedFactor = Mathf.Clamp01(Mathf.Abs(ForwardSpeedMps) / Mathf.Max(0.1f, maxForwardSpeed));
            float dynamicMaxAngle = Mathf.Lerp(maxSteerAngle, minHighSpeedSteerAngle, speedFactor);
            float targetAngle = _rawSteer * dynamicMaxAngle;

            float rate = Mathf.Abs(_rawSteer) > 0.01f ? steerResponseSpeed : steerReturnSpeed;
            _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetAngle, rate * dynamicMaxAngle * Time.fixedDeltaTime);
            SteerNormalized = maxSteerAngle > 0.01f ? _currentSteerAngle / maxSteerAngle : 0f;

            for (int i = 0; i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                if (w.collider != null && w.steerable)
                {
                    w.collider.steerAngle = _currentSteerAngle;
                }
            }
        }

        private void ApplyDriveAndBrakes()
        {
            float activeMaxForward = IsBoosting ? maxForwardSpeed * boostMultiplier : maxForwardSpeed;
            float torqueMultiplier = IsBoosting ? boostMultiplier : 1f;

            const float speedEpsilon = 0.25f;
            bool movingForward = ForwardSpeedMps > speedEpsilon;
            bool movingBackward = ForwardSpeedMps < -speedEpsilon;

            bool braking = false;
            bool reversing = false;
            float appliedMotor = 0f;
            float appliedBrake = 0f;

            if (_rawHandbrake)
            {
                braking = true;
                appliedMotor = 0f;
                appliedBrake = brakeTorque * 0.25f;
            }
            else if (_rawThrottle > 0.01f)
            {
                if (movingBackward)
                {
                    braking = true;
                    appliedBrake = brakeTorque;
                }
                else if (ForwardSpeedMps < activeMaxForward)
                {
                    appliedMotor = _rawThrottle * motorTorque * torqueMultiplier;
                    if (ForwardSpeedMps > activeMaxForward * 0.85f)
                    {
                        float t = Mathf.InverseLerp(activeMaxForward, activeMaxForward * 0.85f, ForwardSpeedMps);
                        appliedMotor *= t;
                    }
                }
            }
            else if (_rawThrottle < -0.01f)
            {
                if (movingForward)
                {
                    braking = true;
                    appliedBrake = brakeTorque;
                }
                else
                {
                    reversing = true;
                    if (ForwardSpeedMps > -maxReverseSpeed)
                    {
                        appliedMotor = _rawThrottle * reverseTorque;
                    }
                }
            }
            else
            {
                // Gentle engine braking when coasting so truck settles smoothly
                appliedBrake = idleDragBrakeTorque;
                reversing = movingBackward;
            }

            IsBraking = braking;
            IsReversing = reversing;

            int drivenCount = 0;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i].collider != null && _wheels[i].driven)
                    drivenCount++;
            }
            float perWheelMotor = drivenCount > 0 ? appliedMotor / (drivenCount * 0.5f) : 0f;

            for (int i = 0; i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                if (w.collider == null) continue;

                w.collider.motorTorque = w.driven ? perWheelMotor : 0f;

                bool isRear = (w == rearLeft || w == rearRight);
                float wb = appliedBrake;
                if (_rawHandbrake && isRear)
                {
                    wb = handbrakeTorque;
                }
                w.collider.brakeTorque = wb;

                if (isRear)
                {
                    var sf = w.collider.sidewaysFriction;
                    sf.stiffness = _rawHandbrake
                        ? w.baseSidewaysStiffness * handbrakeRearStiffnessFactor
                        : w.baseSidewaysStiffness;
                    w.collider.sidewaysFriction = sf;
                }
            }

            // Clamp runaway speed gently
            if (!_rawHandbrake && ForwardSpeedMps > activeMaxForward)
            {
                _rb.linearVelocity -= transform.forward * (ForwardSpeedMps - activeMaxForward) * 0.25f;
            }
            else if (ForwardSpeedMps < -maxReverseSpeed)
            {
                _rb.linearVelocity -= transform.forward * (ForwardSpeedMps + maxReverseSpeed) * 0.25f;
            }
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float stiffness)
        {
            if (left == null || right == null) return;

            float travelL = 1f;
            float travelR = 1f;

            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            if (groundedL && left.suspensionDistance > 0.0001f)
            {
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            }

            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            if (groundedR && right.suspensionDistance > 0.0001f)
            {
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;
            }

            float antiRollForce = (travelL - travelR) * stiffness;

            if (groundedL)
                _rb.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            if (groundedR)
                _rb.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
        }

        private void ApplyDownforce()
        {
            _rb.AddForce(-transform.up * (downforce * CurrentSpeedMps * CurrentSpeedMps * 0.1f));
        }

        private void UpdateWheelVisuals()
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                var w = _wheels[i];
                if (w.collider == null || w.visual == null) continue;

                w.collider.GetWorldPose(out Vector3 worldPos, out _);
                w.visual.position = worldPos;

                // 1 RPM = 360 deg / 60 s = 6 deg/s
                w.spinAngle = Mathf.Repeat(w.spinAngle + w.collider.rpm * 6f * Time.deltaTime, 360f);

                float steer = w.steerable ? w.collider.steerAngle : 0f;
                w.visual.rotation =
                    transform.rotation
                    * Quaternion.AngleAxis(steer, Vector3.up)
                    * Quaternion.AngleAxis(w.spinAngle, Vector3.right)
                    * w.restLocalRotation;
            }
        }

        public void ResetTruck()
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = Vector3.ProjectOnPlane(_initialRotation * Vector3.forward, Vector3.up);

            transform.position = transform.position + Vector3.up * resetHeightOffset;
            transform.rotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        public void RespawnAtStart()
        {
            transform.SetPositionAndRotation(_initialPosition, _initialRotation);
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        public void ConfigureWheels(
            WheelCollider flCol, Transform flVis,
            WheelCollider frCol, Transform frVis,
            WheelCollider rlCol, Transform rlVis,
            WheelCollider rrCol, Transform rrVis)
        {
            frontLeft.collider = flCol;
            frontLeft.visual = flVis;
            frontRight.collider = frCol;
            frontRight.visual = frVis;
            rearLeft.collider = rlCol;
            rearLeft.visual = rlVis;
            rearRight.collider = rrCol;
            rearRight.visual = rrVis;
            ApplyDriveType();
        }
    }
}
