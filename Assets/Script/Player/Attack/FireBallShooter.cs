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

    // Ajouts pour le ciblage
    [SerializeField] private float _targetRange = 15f;
    [SerializeField] private LayerMask _enemyLayer;
    [SerializeField] private float _aimWeightMultiplier = 2f;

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

        // Sélectionne la cible selon le device
        Transform target = SelectTarget();
        if (target == null) return; // pas de cible valide — ne pas tirer

        NetworkObject targetNetworkObject = target.GetComponentInParent<NetworkObject>();
        if (targetNetworkObject == null || !targetNetworkObject.IsSpawned)
            return;

        _currentTarget = targetNetworkObject.transform;
        ShootAtCurrentTargetServerRpc(targetNetworkObject.NetworkObjectId);
    }

    private Transform SelectTarget()
    {
        bool isGamepad = IsUsingGamepad();
        return isGamepad ? SelectTargetGamepad() : SelectTargetMouse();
    }

    private bool IsUsingGamepad()
    {
        PlayerInputController pic = GetComponent<PlayerInputController>();
        if (pic == null) return false;
        return InputManager.Instance.IsGamepad();
    }

    // Ciblage souris — raycast sur l'ennemi cliqué
    private Transform SelectTargetMouse()
    {
        if (Camera.main == null) return null;
        if (Mouse.current == null) return null;
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, _enemyLayer))
            return hit.transform;
        return null;
    }

    // Ciblage manette — ennemi le plus proche devant le joueur
    private Transform SelectTargetGamepad()
    {
        Vector3 forward = transform.forward;
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            _targetRange,
            _enemyLayer
        );
        if (hits.Length == 0) return null;
        Transform best = null;
        float bestScore = float.MinValue;
        foreach (Collider col in hits)
        {
            Vector3 toEnemy = col.transform.position - transform.position;
            float dist = toEnemy.magnitude;
            if (dist < 0.01f) continue;
            float dot = Vector3.Dot(forward, toEnemy.normalized);
            float score = dot * _aimWeightMultiplier - (dist / _targetRange);
            if (score > bestScore)
            {
                bestScore = score;
                best = col.transform;
            }
        }
        return best;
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
