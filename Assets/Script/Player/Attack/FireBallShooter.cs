using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerInfo))]
public class FireBallShooter : NetworkBehaviour
{
    private PlayerInputController _input;
    private PlayerInfo _playerInfo;

    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private float _targetRange = 15f;
    [SerializeField] private LayerMask _enemyLayer;
    [SerializeField] private float _aimWeightMultiplier = 2f;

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

        Transform target = SelectTarget();
        if (target == null)
            return;

        NetworkObject targetNetworkObject = target.GetComponentInParent<NetworkObject>();
        if (targetNetworkObject == null || !targetNetworkObject.IsSpawned)
        {
            Debug.LogWarning("La cible n'a pas de NetworkObject spawné.");
            return;
        }

        ShootAtCurrentTargetServerRpc(targetNetworkObject.NetworkObjectId);
    }

    private Transform SelectTarget()
    {
        PlayerAiming aiming = GetComponent<PlayerAiming>();
        Vector3 aimDir = aiming != null ? aiming.AimDirection : transform.forward;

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

            float dot = Vector3.Dot(aimDir, toEnemy.normalized);
            float score = dot * _aimWeightMultiplier - (dist / _targetRange);

            if (score > bestScore)
            {
                bestScore = score;
                best = col.transform;
            }
        }

        return best;
    }

    [ServerRpc]
    private void ShootAtCurrentTargetServerRpc(ulong targetNetworkObjectId)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetNetworkObjectId, out NetworkObject targetNetworkObject))
        {
            Debug.LogWarning($"Impossible de trouver la cible réseau avec l'id {targetNetworkObjectId}.");
            return;
        }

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
}
