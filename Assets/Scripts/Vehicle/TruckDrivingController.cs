using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Delivery.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public class TruckDrivingController : MonoBehaviour
    {
        [Serializable]
        public class WheelSetup
        {
            public WheelCollider collider;
            public Transform visual;
            public bool steerable;

            [NonSerialized] public Quaternion startRotation;
            [NonSerialized] public float spin;
        }

        [Header("Wheels")]
        [SerializeField] private WheelSetup frontLeft;
        [SerializeField] private WheelSetup frontRight;
        [SerializeField] private WheelSetup rearLeft;
        [SerializeField] private WheelSetup rearRight;

        [Header("Movement")]
        [SerializeField] private float motorTorque = 36f;
        [SerializeField] private float brakeTorque = 75f;
        [SerializeField] private float maxSteerAngle = 32f;

        [Header("Speed Limits")]
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 2.2f;

        [Header("Boost (hold Shift)")]
        [SerializeField] private float boostMultiplier = 1.35f;

        // Used by the camera and the parking zone
        public Rigidbody Body { get; private set; }
        public float CurrentSpeedMps => Body.linearVelocity.magnitude;
        public float NormalizedSpeed => Mathf.Clamp01(CurrentSpeedMps / maxForwardSpeed);

        private WheelSetup[] wheels;
        private float throttle;
        private float steer;
        private bool boost;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = new Vector3(0f, -0.14f, 0.04f); // low, so it doesn't tip over

            wheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
            foreach (var w in wheels)
                w.startRotation = Quaternion.Inverse(transform.rotation) * w.visual.rotation;
        }

        private void Update()
        {
            ReadInput();

            foreach (var w in wheels)
                UpdateWheelVisual(w);
        }

        private void ReadInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            throttle = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle = -1f;

            steer = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer = 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer = -1f;

            boost = kb.leftShiftKey.isPressed;
        }

        private void FixedUpdate()
        {
            float speed = Vector3.Dot(Body.linearVelocity, transform.forward); // negative = reversing
            float multiplier = boost ? boostMultiplier : 1f;
            float motor = 0f;
            float brake = 0f;

            if (throttle > 0f)
            {
                if (speed < -0.25f) brake = brakeTorque;
                else if (speed < maxForwardSpeed * multiplier) motor = motorTorque * multiplier;
            }
            else if (throttle < 0f)
            {
                if (speed > 0.25f) brake = brakeTorque;
                else if (speed > -maxReverseSpeed) motor = -motorTorque;
            }
            else
            {
                brake = brakeTorque * 0.25f; // slow down when no key is pressed
            }

            foreach (var w in wheels)
            {
                w.collider.motorTorque = motor * 0.5f;
                w.collider.brakeTorque = brake;
                if (w.steerable) w.collider.steerAngle = steer * maxSteerAngle;
            }
        }

        private void UpdateWheelVisual(WheelSetup w)
        {
            w.collider.GetWorldPose(out Vector3 position, out _);
            w.spin = Mathf.Repeat(w.spin + w.collider.rpm * 6f * Time.deltaTime, 360f);

            w.visual.position = position;
            w.visual.rotation = transform.rotation
                * Quaternion.AngleAxis(w.collider.steerAngle, Vector3.up)
                * Quaternion.AngleAxis(w.spin, Vector3.right)
                * w.startRotation;
        }
    }
}