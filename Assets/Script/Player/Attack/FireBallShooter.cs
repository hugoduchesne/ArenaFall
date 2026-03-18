using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerInfo))]
public class FireBallShooter : MonoBehaviour
{
    private PlayerInputController _input;
    private PlayerInfo _playerInfo;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private LayerMask targetLayerMask;
    [SerializeField] private float fireRange = 10f;
    [SerializeField] private float delayToFire = 0.3f;

    private Transform _currentTarget;
    private float _nextFireTime;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
    }

    private void Update()
    {
        HandleTargetSelectionAndShoot();
    }

    private void HandleTargetSelectionAndShoot()
    {
        if (!_input.IsDown(EAction.FireBall))
            return;

        if (Time.time < _nextFireTime)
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

        Transform target = FindTargetTransform(hit.collider);
        if (target == null)
        {
            Debug.LogWarning("La cible cliquée n'est pas un ennemi valide.");
            return;
        }

        _currentTarget = target;

        if (!IsValidDistance(projectileSpawnPoint.position, _currentTarget.position))
        {
            Debug.Log("not valid distance");
            return;
        }

        ShootAtCurrentTarget();
    }

    private Transform FindTargetTransform(Collider hitCollider)
    {
        EnemyInfo enemyInfo = hitCollider.GetComponentInParent<EnemyInfo>();
        if (enemyInfo == null)
            return null;

        return enemyInfo.transform;
    }

    private void ShootAtCurrentTarget()
    {
        _nextFireTime = Time.time + delayToFire;

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            projectileSpawnPoint.position,
            Quaternion.identity
        );

        FireBallProjectile projectile = projectileObject.GetComponent<FireBallProjectile>();
        if (projectile == null)
        {
            Debug.LogError("Le prefab du projectile doit avoir un composant FireBallProjectile.");
            Destroy(projectileObject);
            return;
        }

        projectile.Initialize(_currentTarget, _playerInfo);
    }

    private bool IsValidDistance(Vector3 position, Vector3 targetPosition)
    {
        float distance = Vector3.Distance(position, targetPosition);
        Debug.Log(distance);
        return distance <= fireRange;
    }
}