
using Delivery.Vehicle;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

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

        [Header("Visuals")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Material fillMaterial;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private float lineWidth = 0.035f;

        [Header("Colors")]
        [SerializeField] private Color defaultColor = Color.white;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color stopColor = Color.cyan;
        [SerializeField] private Color parkedColor = Color.green;

        public UnityEvent onParked;

        public bool IsParked { get; private set; }
        public float Progress { get; private set; }

        private static readonly int BaseColor =
            Shader.PropertyToID("_BaseColor");

        private BoxCollider chassis;
        private LineRenderer line;
        private MaterialPropertyBlock block;
        private MeshRenderer fillRenderer;

        private void Start()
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
            SetFeedback(defaultColor, "");
        }

        private void Update()
        {
            if (IsParked) return;

            if (!IsInside(out bool touching))
            {
                Progress = 0f;

                SetFeedback(
                    touching ? warningColor : defaultColor,
                    touching ? "Get the whole truck inside" : ""
                );

                return;
            }

            if (!IsAligned())
            {
                Progress = 0f;
                SetFeedback(warningColor, "Align the truck");
                return;
            }

            if (truck.Body.linearVelocity.magnitude > maxStopSpeed)
            {
                Progress = 0f;
                SetFeedback(stopColor, "Stop the truck");
                return;
            }

            Progress += Time.deltaTime / holdSeconds;
            Progress = Mathf.Clamp01(Progress);

            SetFeedback(
                stopColor,
                $"Parking... {Mathf.FloorToInt(Progress * 100)}%"
            );

            if (Progress >= 1f)
            {
                IsParked = true;
                SetFeedback(parkedColor, "Parked Successfully!");
                onParked?.Invoke();
            }
        }

        public void ResetParking()
        {
            IsParked = false;
            Progress = 0f;
            SetFeedback(defaultColor, "");
        }

        private bool IsInside(out bool touching)
        {
            int inside = 0;
            Vector3 half = chassis.size * 0.5f;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = chassis.center +
                        new Vector3(half.x * x, 0, half.z * z);

                    Vector3 point = transform.InverseTransformPoint(
                        chassis.transform.TransformPoint(corner)
                    );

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
            Vector3 direction = Vector3.ProjectOnPlane(
                truck.transform.forward, transform.up
            );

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
            obj.transform.localRotation = Quaternion.Euler(-90, 0, 0);

            line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = lineWidth;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;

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
            obj.transform.localRotation = Quaternion.Euler(90, 0, 0);
            obj.transform.localScale = new Vector3(size.x, size.y, 1);

            Destroy(obj.GetComponent<Collider>());

            fillRenderer = obj.GetComponent<MeshRenderer>();
            fillRenderer.sharedMaterial = fillMaterial;
        }

        private void SetFeedback(Color color, string message)
        {
            if (line != null)
            {
                block.SetColor(BaseColor, color);
                line.SetPropertyBlock(block);
            }

            if (fillRenderer != null)
                fillRenderer.material.SetColor(BaseColor, color);

            if (statusText != null)
                statusText.text = message;
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green;

            Gizmos.DrawWireCube(
                Vector3.up * 0.2f,
                new Vector3(size.x, 0.4f, size.y)
            );

            Gizmos.DrawLine(
                Vector3.zero,
                Vector3.forward * size.y * 0.5f
            );
        }
    }
}
