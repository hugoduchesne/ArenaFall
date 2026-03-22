using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerInfo))]
public class FireBallShooter : MonoBehaviour
{
    private PlayerInputController _input;
    private PlayerInfo _playerInfo;
    private PlayerInput _playerInput;

    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private float fireRange = 10f;
    [SerializeField] private float delayToFire = 0.3f;

    [SerializeField] private float targetRange = 15f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float aimWeightMultiplier = 2f;

    private Transform _currentTarget;
    private float _nextFireTime;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
        _playerInput = GetComponent<PlayerInput>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        if (_playerInfo.IsDead()) return;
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

        Transform target = SelectTarget();
        if (target == null)
            return;

        if (!IsValidDistance(projectileSpawnPoint.position, target.position))
        {
            Debug.Log("not valid distance");
            return;
        }

        _currentTarget = target;
        ShootAtCurrentTarget();
    }

    private Transform SelectTarget()
    {
        return IsUsingGamepad() ? SelectTargetGamepad() : SelectTargetMouse();
    }

    private bool IsUsingGamepad()
    {
        if (_playerInput == null)
            return false;

        return _playerInput.currentControlScheme != null &&
               _playerInput.currentControlScheme.ToLower().Contains("gamepad");
    }

    private Transform SelectTargetMouse()
    {
        if (playerCamera == null || Mouse.current == null)
            return null;

        Ray ray = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, enemyLayer))
        {
            EnemyInfo enemyInfo = hit.collider.GetComponentInParent<EnemyInfo>();
            if (enemyInfo != null)
                return enemyInfo.transform;
        }

        return null;
    }

    private Transform SelectTargetGamepad()
    {
        Vector3 forward = transform.forward;

        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            targetRange,
            enemyLayer
        );

        if (hits.Length == 0)
            return null;

        Transform best = null;
        float bestScore = float.MinValue;

        foreach (Collider col in hits)
        {
            EnemyInfo enemyInfo = col.GetComponentInParent<EnemyInfo>();
            if (enemyInfo == null)
                continue;

            Vector3 toEnemy = enemyInfo.transform.position - transform.position;
            float dist = toEnemy.magnitude;

            if (dist < 0.01f)
                continue;

            float dot = Vector3.Dot(forward, toEnemy.normalized);
            float score = dot * aimWeightMultiplier - (dist / targetRange);

            if (score > bestScore)
            {
                bestScore = score;
                best = enemyInfo.transform;
            }
        }

        return best;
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
        
        Debug.Log("lance projectile");
        projectile.Initialize(_currentTarget, _playerInfo);
    }

    private bool IsValidDistance(Vector3 position, Vector3 targetPosition)
    {
        float distance = Vector3.Distance(position, targetPosition);
        return distance <= fireRange;
    }
}