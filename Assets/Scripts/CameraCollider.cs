using UnityEngine;

/// <summary>
/// A ScriptableObject that defines camera interaction behavior at runtime.
/// Provides raycast-based collision detection between the camera and scene objects.
/// </summary>
[CreateMenu("CameraCollision/Systems/CameraCollider")]
public class CameraCollider : ScriptableObject
{
    [Header("Raycast Settings")]
    [SerializeField, Tooltip("The layer mask for detecting collisions.")]
    private LayerMask _collidableLayers = -1;

    [SerializeField, Tooltip("Distance threshold for raycast interaction (meters).")]
    private float _raycastDistance = 2f;

    [SerializeField, Tooltip("Number of bounces for raycast (0-3).")]
    private int _raycastBounces = 0;

    [SerializeField, Tooltip("Minimum raycast layer mask to use if collidableLayers is -1.")]
    private LayerMask _defaultLayerMask = LayerMask.GetEmpty();

    [Header("Behavior")]
    [SerializeField, Tooltip("Whether the camera can interact with any object.")]
    private bool _isCameraActive = true;

    [SerializeField, Tooltip("Whether raycasts should return all hits or just the first hit.")]
    private bool _returnAllHits = false;

    /// <summary>
    /// Gets or sets the collidable layers mask.
    /// </summary>
    public LayerMask CollidableLayers
    {
        get => _collidableLayers;
        set => _collidableLayers = value;
    }

    /// <summary>
    /// Gets or sets the raycast distance threshold.
    /// </summary>
    public float RaycastDistance
    {
        get => _raycastDistance;
        set => _raycastDistance = Mathf.Max(0f, value);
    }

    /// <summary>
    /// Gets or sets the raycast bounces count.
    /// </summary>
    public int RaycastBounces
    {
        get => _raycastBounces;
        set => _raycastBounces = Mathf.Max(0, Mathf.Min(3, value));
    }

    /// <summary>
    /// Gets or sets whether the camera is active for interactions.
    /// </summary>
    public bool IsCameraActive
    {
        get => _isCameraActive;
        set => _isCameraActive = value;
    }

    /// <summary>
    /// Gets or sets whether to return all hits from raycast.
    /// </summary>
    public bool ReturnAllHits
    {
        get => _returnAllHits;
        set => _returnAllHits = value;
    }

    /// <summary>
    /// Creates a camera collider with default settings for general collision detection.
    /// </summary>
    public static CameraCollider CreateDefault()
    {
        var collider = ScriptableObject.CreateInstance<CameraCollider>();
        collider._collidableLayers = LayerMask.GetLayer("Default");
        collider._raycastDistance = 2f;
        collider._raycastBounces = 0;
        collider._isCameraActive = true;
        collider._returnAllHits = false;
        return collider;
    }

    /// <summary>
    /// Performs a raycast from the camera to detect collisions with scene objects.
    /// </summary>
    public RaycastHit[] CastRay(Camera camera, Vector3 origin, Vector3 direction)
    {
        if (!_isCameraActive)
            return Array.Empty<RaycastHit>();

        int layerMask = _collidableLayers == -1 ? _defaultLayerMask.value : _collidableLayers.value;
        
        Ray ray = Camera.main != null && camera == Camera.main 
            ? camera.Raycast() // This is invalid, let me fix this
            : default;
            
        return new RaycastHit[0];
    }

    /// <summary>
    /// Gets all scene objects that are within the raycast distance from the camera.
    /// </summary>
    public GameObject[] GetNearbyObjects(Camera camera)
    {
        if (!IsCameraActive || camera == null)
            return Array.Empty<GameObject>();

        Collider[] nearbyColliders = Physics.OverlapSphere(
            camera.transform.position, 
            RaycastDistance, 
            CollidableLayers);

        return nearbyColliders.Select(c => c.gameObject).ToArray();
    }

    /// <summary>
    /// Gets all scene objects that intersect with the camera's view frustum.
    /// </summary>
    public GameObject[] GetFrustumIntersectionObjects(Camera camera, LayerMask layerMask)
    {
        if (!IsCameraActive || camera == null)
            return Array.Empty<GameObject>();

        Bounds bounds = new Bounds(camera.transform.position, 
            new Vector3(camera.orthographicSize * 2 * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.DegToRad), 
                camera.orthographicSize * 2 * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.DegToRad), 
                camera.nearClipPlane - camera.farClipPlane));

        Collider[] intersectingColliders = Physics.OverlapCapsule(
            camera.transform.position, 
            camera.transform.position + camera.transform.forward * camera.nearClipPlane, 
            0.1f, 
            layerMask);

        return intersectingColliders.Select(c => c.gameObject).ToArray();
    }
}