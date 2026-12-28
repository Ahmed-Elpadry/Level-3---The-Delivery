using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sets up the canvas hierarchy with CameraCollider for UIRaycastInteractor.
/// Creates Canvas -> CameraCollider as the root UI element in the active scene.
/// </summary>
[RequireComponent(typeof(CameraCollider))]
public class SetupCanvasHierarchy : MonoBehaviour
{
    [ContextMenu("Create Root Canvas")]
    public void CreateRootCanvas()
    {
        // Find active camera for Canvas setup
        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            Debug.LogWarning("No main camera found. Creating one...");
            GameObject camGO = new GameObject("MainCamera");
            Camera camComponent = camGO.AddComponent<Camera>();
            camComponent.targetTexture = null;
            camComponent.depth = 0;
            mainCamera = camGO.GetComponent<Camera>();
        }

        // Create Canvas root
        GameObject canvasGO = new GameObject("Canvas");
        
        // Add standard canvas components
        SetupCanvasComponents(canvasGO, mainCamera);
        
        // Position at origin
        canvasGO.transform.position = Vector3.zero;
        canvasGO.transform.localScale = Vector3.one;

        Debug.Log($"[SetupCanvasHierarchy] Canvas created with instance ID: {canvasGO.GetInstanceID()}");
    }

    /// <summary>
    /// Adds all necessary components to a Canvas GameObject.
    /// </summary>
    private void SetupCanvasComponents(GameObject canvas, Camera mainCamera)
    {
        // Canvas component
        Canvas canvasComp = canvas.AddComponent<Canvas>();
        canvasComp.raycastTarget = true;
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;

        // Canvas Scaler for DPI scaling
        CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
        scaler.scaleWithScreenDPI = true;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScalingWithScreenSize;

        // Graphics Raycaster for ray-based UI interaction
        GraphicRaycaster raycaster = canvas.AddComponent<GraphicRaycaster>();

        // CameraCollider - required for UIRaycastInteractor
        CameraCollider cameraCollider = canvas.AddComponent<CameraCollider>();
        cameraCollider.camera = mainCamera;
        cameraCollider.usePlaneZ = true;
        cameraCollider.near = 0.01f;

        Debug.Log($"[SetupCanvasHierarchy] Added CameraCollider (instance ID: {cameraCollider.GetInstanceID()})");
    }
}