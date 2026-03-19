using UnityEngine;

public class PlayerCameraController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;

    private void Awake()
    {
        if (playerCamera != null)
            playerCamera.gameObject.SetActive(true);
    }
}