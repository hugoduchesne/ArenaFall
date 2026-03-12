using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputController))]
public class FireBallShooter : NetworkBehaviour
{
    private PlayerInputController _input;
    private PlayerInfo _playerInfo;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private LayerMask targetLayerMask;

    private Transform _currentTarget;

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

        Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, targetLayerMask))
        {
            Transform target = FindTargetRoot(hit.collider);

            if (target != null)
            {
                _currentTarget = target;
                ShootAtCurrentTarget();
            }
        }
    }

    private Transform FindTargetRoot(Collider hitCollider)
    {
        EnemyInfo enemyInfo = hitCollider.GetComponentInParent<EnemyInfo>();
        if (enemyInfo != null)
        {
            return enemyInfo.transform;
        }

        return null;
    }

    private void ShootAtCurrentTarget()
    {
        if (_currentTarget == null)
            return;

        if (projectilePrefab == null || projectileSpawnPoint == null)
        {
            Debug.LogError("Projectile prefab ou spawn point manquant.");
            return;
        }

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            projectileSpawnPoint.position,
            Quaternion.identity
        );

        FireBallProjectile projectile = projectileObject.GetComponent<FireBallProjectile>();
        if (projectile != null)
        {
            projectile.Initialize(_currentTarget, _playerInfo);
        }
    }
}