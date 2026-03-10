using Unity.Netcode;
using UnityEngine;

public class PlayerCameraController : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;
    
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        bool isLocalOwner = IsOwner;

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(isLocalOwner);
    }
}