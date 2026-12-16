using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    [Header("Cámaras")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera robotCamera;

    [Header("Cámara inicial (Q = Main, E = Robot)")]
    [SerializeField] private bool startWithMainCamera = true;

    private void Start()
    {
        SetActiveCamera(startWithMainCamera ? mainCamera : robotCamera);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            SetActiveCamera(mainCamera);
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            SetActiveCamera(robotCamera);
        }
    }

    private void SetActiveCamera(Camera targetCamera)
    {
        if (targetCamera == null) return;

        if (mainCamera != null)
            mainCamera.gameObject.SetActive(targetCamera == mainCamera);

        if (robotCamera != null)
            robotCamera.gameObject.SetActive(targetCamera == robotCamera);
    }
}