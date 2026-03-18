using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerInfo))]
public class FireBallShooter : NetworkBehaviour
{
    private PlayerInputController _input;
    private PlayerInfo _playerInfo;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private LayerMask targetLayerMask;
    [SerializeField] private float fireRange = 10f;
    [SerializeField] private float delayToFire = 0.3f; //per second
    

    private Transform _currentTarget;
    private float _nextFireTime;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
    }

    private void Update()
    {
        if (!IsOwner) return;

        HandleTargetSelectionAndShoot();
    }

    private void HandleTargetSelectionAndShoot()
    {
        if (!_input.IsDown(EAction.FireBall))
            return;

        if (playerCamera == null)
        {
            Debug.LogError("Player camera manquante.");
            return;
        }

        if (projectilePrefab == null)
        {
            Debug.LogError("Projectile prefab manquant.");
            return;
        }

        if (projectileSpawnPoint == null)
        {
            Debug.LogError("Projectile spawn point manquant.");
            return;
        }

        if (Mouse.current == null)
        {
            Debug.LogError("Mouse.current est null.");
            return;
        }

        Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, targetLayerMask))
            return;
        

        NetworkObject targetNetworkObject = FindTargetNetworkObject(hit.collider);
        if (targetNetworkObject == null)
        {
            Debug.LogWarning("La cible cliquée n'a pas de NetworkObject.");
            return;
        }

        if (!targetNetworkObject.IsSpawned)
        {
            Debug.LogWarning($"La cible réseau {targetNetworkObject.name} n'est pas spawnée.");
            return;
        }
        
        

        _currentTarget = targetNetworkObject.transform;

        if (!isValidDistance(projectileSpawnPoint.position, _currentTarget.position))
        {
            Debug.Log("not valid distance");
            return;
        }

        ShootAtCurrentTargetServerRpc(targetNetworkObject.NetworkObjectId);
    }

    private NetworkObject FindTargetNetworkObject(Collider hitCollider)
    {
        EnemyInfo enemyInfo = hitCollider.GetComponentInParent<EnemyInfo>();
        if (enemyInfo == null)
            return null;

        return enemyInfo.GetComponentInParent<NetworkObject>();
    }

    [ServerRpc]
    private void ShootAtCurrentTargetServerRpc(ulong targetNetworkObjectId)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetNetworkObjectId, out NetworkObject targetNetworkObject))
        {
            Debug.LogWarning($"Impossible de trouver la cible réseau avec l'id {targetNetworkObjectId}.");
            return;
        }
        
        if (projectileSpawnPoint == null)
        {
            Debug.LogError("Projectile spawn point manquant côté serveur.");
            return;
        }
        
        //Handle fire rate
        if (Time.time < _nextFireTime)
        {
            Debug.Log(_nextFireTime - Time.time);
            return;
        }
        _nextFireTime = Time.time + delayToFire;
        Debug.Log(_nextFireTime);

        
        GameObject projectileObject = Instantiate(
            projectilePrefab,
            projectileSpawnPoint.position,
            Quaternion.identity
        );

        NetworkObject projectileNetworkObject = projectileObject.GetComponent<NetworkObject>();
        if (projectileNetworkObject == null)
        {
            Debug.LogError("Le prefab du projectile doit avoir un NetworkObject.");
            Destroy(projectileObject);
            return;
        }

        FireBallProjectile projectile = projectileObject.GetComponent<FireBallProjectile>();
        if (projectile == null)
        {
            Debug.LogError("Le prefab du projectile doit avoir un composant FireBallProjectile.");
            Destroy(projectileObject);
            return;
        }
        projectile.Initialize(targetNetworkObject.transform, _playerInfo);
        projectileNetworkObject.Spawn();
    }


    private bool isValidDistance(Vector3 position, Vector3 targetPosition)
    {
        float distance = Vector3.Distance(position, targetPosition);
        Debug.Log(distance);
        return distance <= fireRange;
    }
}