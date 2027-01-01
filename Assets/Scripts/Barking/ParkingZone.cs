using Delivery.Vehicle;
using UnityEngine;
using UnityEngine.Events;
using System;
using UnityEngine.UI;

namespace Delivery.Parking
{
    public class ParkingZone : MonoBehaviour
    {
        [Header("Truck")]
        [SerializeField] private TruckDrivingController truck;

        [Header("Parking Settings")]
        [SerializeField] private Vector2 size = new Vector2(0.6f, 1.3f);
        [SerializeField] private float maxAngle = 15f;
        [SerializeField] private bool allowEitherDirection = true;
        [SerializeField] private float maxStopSpeed = 0.05f;
        [SerializeField] private float holdSeconds = 1.5f;

        [Header("Progress Bar")]
        [SerializeField] private Slider progressBar;

        [Header("Visuals")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Material fillMaterial;
        [SerializeField] private float lineWidth = 0.035f;

        [Header("Colors")]
        [SerializeField] private Color defaultColor = Color.white;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color stopColor = Color.cyan;
        [SerializeField] private Color parkedColor = Color.green;

        public UnityEvent onParked;

        public bool IsParked { get; private set; }
        public float Progress { get; private set; }
        public bool IsActiveZone { get; private set; }
        public bool IsTruckTouching { get; private set; }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private BoxCollider chassis;
        private LineRenderer line;
        private MaterialPropertyBlock block;
        private MeshRenderer fillRenderer;

        private void Awake()
        {
            if (truck == null)
                truck = FindAnyObjectByType<TruckDrivingController>();

            if (truck != null)
            {
                foreach (var box in truck.GetComponentsInChildren<BoxCollider>())
                {
                    if (!box.isTrigger)
                    {
                        chassis = box;
                        break;
                    }
                }
            }

            if (chassis == null)
            {
                Debug.LogError("ParkingZone: Truck collider not found.");
                enabled = false;
                return;
            }

            BuildOutline();
            BuildFill();
            SetColor(defaultColor);
            ShowVisuals(false);
        }

        /// <summary>Only the active zone can be parked in and drives the slider.</summary>
        public void SetActiveZone(bool active)
        {
            IsActiveZone = active;
            ShowVisuals(active);
            if (!active) return;

            if (progressBar != null)
            {
                progressBar.minValue = 0f;
                progressBar.maxValue = 1f;
            }
            ResetParking();
        }

        private void ShowVisuals(bool visible)
        {
            if (line != null) line.enabled = visible;
            if (fillRenderer != null) fillRenderer.enabled = visible;
        }

        private void Update()
        {
            // Inactive zones must not touch the shared slider.
            if (!IsActiveZone) return;

            bool inside = IsInside(out bool touching);
            IsTruckTouching = touching;

            // Stays parked (and the slider stays full) until the next zone starts.
            if (IsParked) return;

            if (!inside)
            {
                ResetProgress();
                SetColor(touching ? warningColor : defaultColor);
                return;
            }

            if (!IsAligned())
            {
                ResetProgress();
                SetColor(warningColor);
                return;
            }

            if (truck.Body.linearVelocity.magnitude > maxStopSpeed)
            {
                ResetProgress();
                SetColor(stopColor);
                return;
            }

            Progress = Mathf.Clamp01(Progress + Time.deltaTime / Mathf.Max(0.01f, holdSeconds));

            if (progressBar != null)
                progressBar.value = Progress;

            SetColor(stopColor);

            if (Progress >= 1f)
            {
                IsParked = true;
                SetColor(parkedColor);
                onParked?.Invoke();
            }
        }

        private void ResetProgress()
        {
            Progress = 0f;

            if (progressBar != null)
                progressBar.value = 0f;
        }

        public void ResetParking()
        {
            IsParked = false;
            ResetProgress();
            SetColor(defaultColor);
        }

        private bool IsInside(out bool touching)
        {
            int inside = 0;
            Vector3 half = chassis.size * 0.5f;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = chassis.center + new Vector3(half.x * x, 0f, half.z * z);
                    Vector3 point = transform.InverseTransformPoint(chassis.transform.TransformPoint(corner));

                    if (Mathf.Abs(point.x) <= size.x * 0.5f &&
                        Mathf.Abs(point.z) <= size.y * 0.5f &&
                        Mathf.Abs(point.y) <= 1f)
                    {
                        inside++;
                    }
                }
            }

            touching = inside > 0;
            return inside == 4;
        }

        private bool IsAligned()
        {
            Vector3 direction = Vector3.ProjectOnPlane(truck.transform.forward, transform.up);
            float angle = Vector3.Angle(direction, transform.forward);

            if (allowEitherDirection)
                angle = Mathf.Min(angle, 180f - angle);

            return angle <= maxAngle;
        }

        private void BuildOutline()
        {
            GameObject obj = new GameObject("Outline");
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = Vector3.up * 0.015f;
            obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = lineWidth;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float w = size.x * 0.5f;
            float l = size.y * 0.5f;
            line.positionCount = 4;
            line.SetPositions(new Vector3[]
            {
                new Vector3(-w, -l),
                new Vector3(-w, l),
                new Vector3(w, l),
                new Vector3(w, -l)
            });

            block = new MaterialPropertyBlock();
        }

        private void BuildFill()
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            obj.name = "Fill";
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = Vector3.up * 0.01f;
            obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            obj.transform.localScale = new Vector3(size.x, size.y, 1f);

            Destroy(obj.GetComponent<Collider>());
            fillRenderer = obj.GetComponent<MeshRenderer>();
            fillRenderer.sharedMaterial = fillMaterial;
        }

        private void SetColor(Color color)
        {
            if (line != null)
            {
                block.SetColor(BaseColor, color);
                line.SetPropertyBlock(block);
            }

            if (fillRenderer != null)
                fillRenderer.material.SetColor(BaseColor, color);
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(Vector3.up * 0.2f, new Vector3(size.x, 0.4f, size.y));
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * size.y * 0.5f);
        }
    }
}