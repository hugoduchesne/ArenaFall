using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class FireBallProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private LayerMask enemyLayerMask;
    
    
    [Header("VFX")]
    [SerializeField] private PooledVFX explosionPrefab;

    [Header("SFX")]
    [SerializeField] private AudioClip startFireBallClip;
    [SerializeField] private AudioClip destroyFireBallClip;
    [SerializeField] private float minSoundDistance = 2f;
    [SerializeField] private float maxSoundDistance = 50f;

    private PlayerInfo _ownerPlayerInfo;
    private Transform _target;
    private SphereCollider _collider;

    private float _damageMultiplier = 1f;
    private float _scaleMultiplier = 1f;

    private Vector3 _baseScale;
    private float _baseColliderRadius;

    private readonly HashSet<IDamageable> _alreadyHit = new();

    private bool _hasStartedMoving = false;
    private GameLoopSoundSetting _soundSetting;

    private void Awake()
    {
        _collider = GetComponent<SphereCollider>();
        _baseScale = transform.localScale;
        _baseColliderRadius = _collider.radius;
        _soundSetting = GameLoop.Instance.GetComponent<GameLoopSoundSetting>();
    }

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Initialize(
        Transform target,
        PlayerInfo ownerPlayerInfo,
        float damageMultiplier = 1f,
        float scaleMultiplier = 1f
    )
    {
        _target = target;
        _ownerPlayerInfo = ownerPlayerInfo;

        _damageMultiplier = Mathf.Clamp(damageMultiplier, 1f, 2f);
        _scaleMultiplier = Mathf.Clamp(scaleMultiplier, 1f, 2f);

        transform.localScale = _baseScale * _scaleMultiplier;
        _collider.radius = _baseColliderRadius * _scaleMultiplier;
    }

    private void Update()
    {
        if (_target == null)
        {
            DestroyProjectile();
            return;
        }

        HandleStartFireBallSound();

        Vector3 targetPosition = GetTargetCenter(_target);

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            speed * Time.deltaTime
        );

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
        {
            TryDamage(_target);
            DestroyProjectile();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_ownerPlayerInfo != null && other.transform.IsChildOf(_ownerPlayerInfo.transform))
            return;

        bool isEnemy = (enemyLayerMask.value & (1 << other.gameObject.layer)) != 0;

        if (!isEnemy)
        {
            DestroyProjectile();
            return;
        }

        if (TryDamage(other.transform))
        {
            DestroyProjectile();
        }
    }

    private bool TryDamage(Transform targetTransform)
    {
        IDamageable damageable = targetTransform.GetComponentInParent<IDamageable>();
        if (damageable == null) return false;

        if (_alreadyHit.Contains(damageable)) return false;

        _alreadyHit.Add(damageable);

        int baseDamage = _ownerPlayerInfo != null ? _ownerPlayerInfo.GetFireBallDamage() : 0;
        int finalDamage = Mathf.RoundToInt(baseDamage * _damageMultiplier);

        GameObject attacker = _ownerPlayerInfo != null ? _ownerPlayerInfo.gameObject : null;

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(
            finalDamage,
            transform.position,
            attacker
        );

        damageable.TakeDamage(damageInfo);
        return true;
    }

    private Vector3 GetTargetCenter(Transform target)
    {
        Collider collider = target.GetComponentInChildren<Collider>();
        if (collider != null)
        {
            return collider.bounds.center;
        }

        return target.position;
    }

    private void DestroyProjectile()
    {
        if (explosionPrefab != null && VFXPool.Instance != null)
        {
            VFXPool.Instance.Spawn(explosionPrefab, transform.position, Quaternion.identity);
        }
        HandleDestroyFireBallSound();
        Destroy(gameObject);
    }

    private void HandleDestroyFireBallSound()
    {
        if ( destroyFireBallClip == null)
            return;
        
        if (_soundSetting == null)
            return;
        
        float volume = _soundSetting.GetFireBallImpactVolumeNormalized();
        SpatialSfxPlayer.PlayClipAtPosition(
            destroyFireBallClip,
            transform.position,
            volume,
            minSoundDistance,
            maxSoundDistance
        );
        
    }
    
    private void HandleStartFireBallSound()
    {
        if (_hasStartedMoving)
            return;

        _hasStartedMoving = true;

        if (startFireBallClip == null)
            return;
        
        if (_soundSetting == null)
            return;

        float volume = _soundSetting.GetFireBallStartVolumeNormalized();

        SpatialSfxPlayer.PlayClipAtPosition(
            startFireBallClip,
            transform.position,
            volume,
            minSoundDistance,
            maxSoundDistance
        );
    }
}