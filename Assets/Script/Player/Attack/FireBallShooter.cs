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

    [Header("Fire")]
    [SerializeField] private float fireRange = 10f;
    [SerializeField] private float delayToFire = 0.3f;

    [Header("Charge")]
    [SerializeField] private float maxChargeDuration = 1.5f;
    [SerializeField] private float maxScaleMultiplier = 2f;
    [SerializeField] private float maxDamageMultiplier = 2f;

    [Header("Preview")]
    [SerializeField] private GameObject chargePreviewPrefab;
    [SerializeField] private Vector3 previewOffset = new Vector3(0f, 2f, 0f);

    [Header("Target")]
    [SerializeField] private float targetRange = 15f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float aimWeightMultiplier = 2f;

    private Transform _currentTarget;
    private float _nextFireTime;

    private bool _isCharging;
    private float _chargeStartTime;

    private GameObject _chargePreviewInstance;
    private Vector3 _previewBaseScale = Vector3.one;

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
        if (_playerInfo.IsDead() || GameSessionManager.Instance.State != GameState.Playing)
        {
            CancelCharge();
            return;
        }

        HandleChargeAndShoot();
        UpdateChargePreview();
    }

    private void HandleChargeAndShoot()
    {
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

        if (_input.IsDown(EAction.FireBall))
        {
            TryStartCharge();
        }

        if (_isCharging && _input.IsPressed(EAction.FireBall))
        {
            Transform target = SelectTarget();
            if (target != null && IsValidDistance(projectileSpawnPoint.position, target.position))
            {
                _currentTarget = target;
            }
        }

        if (_isCharging && _input.IsReleased(EAction.FireBall))
        {
            ReleaseCharge();
        }
    }

    private void TryStartCharge()
    {
        if (Time.time < _nextFireTime)
            return;

        Transform target = SelectTarget();
        if (target == null)
            return;

        if (!IsValidDistance(projectileSpawnPoint.position, target.position))
            return;

        _currentTarget = target;
        _isCharging = true;
        _chargeStartTime = Time.time;

        CreateChargePreview();
    }

    private void ReleaseCharge()
    {
        _isCharging = false;

        if (_currentTarget == null)
        {
            DestroyChargePreview();
            return;
        }

        if (!IsValidDistance(projectileSpawnPoint.position, _currentTarget.position))
        {
            DestroyChargePreview();
            return;
        }

        float heldTime = Time.time - _chargeStartTime;
        float chargeRatio = Mathf.Clamp01(heldTime / maxChargeDuration);

        float scaleMultiplier = Mathf.Lerp(1f, maxScaleMultiplier, chargeRatio);
        float damageMultiplier = Mathf.Lerp(1f, maxDamageMultiplier, chargeRatio);

        DestroyChargePreview();
        ShootAtCurrentTarget(scaleMultiplier, damageMultiplier);
    }

    private void CancelCharge()
    {
        _isCharging = false;
        _currentTarget = null;
        DestroyChargePreview();
    }

    private void CreateChargePreview()
    {
        DestroyChargePreview();

        if (chargePreviewPrefab == null)
            return;

        _chargePreviewInstance = Instantiate(
            chargePreviewPrefab,
            projectileSpawnPoint.position + previewOffset,
            Quaternion.identity
        );

        _previewBaseScale = _chargePreviewInstance.transform.localScale;

        Collider previewCollider = _chargePreviewInstance.GetComponent<Collider>();
        if (previewCollider != null)
            previewCollider.enabled = false;

        Rigidbody rb = _chargePreviewInstance.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = true;

        FireBallProjectile projectile = _chargePreviewInstance.GetComponent<FireBallProjectile>();
        if (projectile != null)
            projectile.enabled = false;
    }

    private void UpdateChargePreview()
    {
        if (!_isCharging || _chargePreviewInstance == null)
            return;

        _chargePreviewInstance.transform.position = projectileSpawnPoint.position + previewOffset;

        float heldTime = Time.time - _chargeStartTime;
        float chargeRatio = Mathf.Clamp01(heldTime / maxChargeDuration);
        float scaleMultiplier = Mathf.Lerp(1f, maxScaleMultiplier, chargeRatio);

        _chargePreviewInstance.transform.localScale = _previewBaseScale * scaleMultiplier;
    }

    private void DestroyChargePreview()
    {
        if (_chargePreviewInstance != null)
        {
            Destroy(_chargePreviewInstance);
            _chargePreviewInstance = null;
        }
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

    private void ShootAtCurrentTarget(float scaleMultiplier, float damageMultiplier)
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

        projectile.Initialize(_currentTarget, _playerInfo, damageMultiplier, scaleMultiplier);
    }

    private bool IsValidDistance(Vector3 position, Vector3 targetPosition)
    {
        float distance = Vector3.Distance(position, targetPosition);
        return distance <= fireRange;
    }
}
