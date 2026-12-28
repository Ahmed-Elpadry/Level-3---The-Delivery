using UnityEngine;
using CameraCollision.Systems;

/// <summary>
/// Attaches the CameraCollider component to handle camera UI attachment logic.
/// Enables runtime interaction between the camera and scene objects for attaching/colliding with UI elements.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraColliderAttachment : MonoBehaviour
{
    [Header("Camera Collider")]
    [SerializeField, Tooltip("The CameraCollider ScriptableObject instance.")]
    private CameraCollider _cameraCollider;

    [Header("UI Attachment Settings")]
    [SerializeField, Tooltip("Whether to automatically attach UI elements when they enter the camera view.")]
    private bool _autoAttachUI = false;

    [SerializeField, Tooltip("Distance threshold for UI attachment (meters).")]
    private float _attachmentDistance = 0.5f;

    [SerializeField, Tooltip("Layers that should be considered for UI attachment.")]
    private LayerMask _uiAttachmentLayers = -1;

    [Header("Interaction Behavior")]
    [SerializeField, Tooltip("Whether to enable raycast-based detection for camera interaction.")]
    private bool _enableRaycastDetection = true;

    [SerializeField, Tooltip("The target transform to attach UI elements to (can be null).")]
    private Transform _attachmentTarget;

    [Header("Runtime Settings")]
    [SerializeField, Tooltip("Whether the attachment system is active at runtime.")]
    private bool _isAttachmentActive = true;

    private Camera _camera;
    private bool _hasCameraCollider;

    /// <summary>
    /// Gets the camera collider instance.
    /// </summary>
    public CameraCollider CameraCollider => _cameraCollider;

    /// <summary>
    /// Gets whether the attachment system is active.
    /// </summary>
    public bool IsAttachmentActive => _isAttachmentActive;

    /// <summary>
    /// The camera component on this GameObject.
    /// </summary>
    public Camera Camera
    {
        get => _camera;
        private set => _camera = value;
    }

    protected virtual void Awake()
    {
        // Get the camera component if not already assigned
        _camera = GetComponent<Camera>();
        _hasCameraCollider = false;
        
        // Apply default values if no Collider is assigned
        if (_cameraCollider == null)
        {
            _cameraCollider = CameraCollider.CreateDefault();
        }

        InitializeComponent();
    }

    /// <summary>
    /// Initializes the camera collider component with runtime configuration.
    /// </summary>
    protected virtual void InitializeComponent()
    {
        if (_cameraCollider == null)
        {
            _cameraCollider = CameraCollider.CreateDefault();
            _hasCameraCollider = true;
        }

        // Ensure camera is not null
        if (_camera == null && TryGetComponent(out Camera cam))
        {
            _camera = cam;
        }
    }

    protected virtual void OnEnable()
    {
        if (!_isAttachmentActive || _camera == null)
            return;

        // Register for collision events if needed
        InitializeRaycastDetection();
    }

    protected virtual void OnDisable()
    {
        CleanupRaycastDetection();
    }

    protected virtual void LateUpdate()
    {
        if (!_isAttachmentActive || _camera == null)
            return;

        HandleCameraInteraction();
    }

    /// <summary>
    /// Handles runtime camera interaction and UI attachment logic.
    /// </summary>
    protected virtual void HandleCameraInteraction()
    {
        if (_enableRaycastDetection)
        {
            PerformRaycastDetection();
        }

        HandleUIAttachment();
    }

    /// <summary>
    /// Performs raycast-based collision detection from the camera.
    /// </summary>
    protected virtual void PerformRaycastDetection()
    {
        if (_cameraCollider == null)
            return;

        // Cast a ray in the camera's main view direction
        Ray ray = _camera.ViewportPointToRay(0.5f, 0.5f);
        
        if (ray.origin.IsValid() && ray.direction != Vector3.zero)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, _cameraCollider.RaycastDistance, _cameraCollider.CollidableLayers);

            foreach (var hit in hits)
            {
                ProcessRaycastHit(hit);
            }
        }
    }

    /// <summary>
    /// Processes a raycast hit event.
    /// </summary>
    protected virtual void ProcessRaycastHit(RaycastHit hit)
    {
        // Default implementation - can be overridden in subclasses
    }

    /// <summary>
    /// Handles automatic UI attachment when objects enter the camera view.
    /// </summary>
    protected virtual void HandleUIAttachment()
    {
        if (!_autoAttachUI || _cameraCollider == null)
            return;

        // Check for objects within attachment distance
        Collider[] nearbyColliders = Physics.OverlapSphere(
            _camera.transform.position, 
            _attachmentDistance, 
            _uiAttachmentLayers != -1 ? _uiAttachmentLayers : LayerMask.GetLayer("Default") | LayerMask.GetLayer("UI"));

        foreach (var collider in nearbyColliders)
        {
            if (!_isAttachedTo(collider))
            {
                AttachToCamera(colider);
            }
        }
    }

    /// <summary>
    /// Attaches a target object to the camera.
    /// </summary>
    protected virtual void AttachToCamera(Collider collider)
    {
        // Default implementation - create attachment logic here
        Debug.Log($"Attached object {collider.gameObject.name} to camera");
    }

    /// <summary>
    /// Checks if a collider is currently attached to the camera.
    /// </summary>
    protected virtual bool _isAttachedTo(Collider collider)
    {
        return false; // Default: nothing attached
    }

    private void InitializeRaycastDetection()
    {
        // Setup raycast detection initialization
    }

    private void CleanupRaycastDetection()
    {
        // Cleanup any temporary resources
    }
}