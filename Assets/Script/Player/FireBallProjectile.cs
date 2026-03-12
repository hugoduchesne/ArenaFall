using UnityEngine;
using System.Collections.Generic;

public class FireBallProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 5f;
    
    private PlayerInfo _ownerPlayerInfo;
    private readonly HashSet<IDamageable> _alreadyHit = new();

    private Transform _target;

    public void Initialize(Transform target, PlayerInfo ownerPlayerInfo)
    {
        _target = target;
        _ownerPlayerInfo = ownerPlayerInfo;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (_target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPosition = GetTargetCenter(_target);

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            speed * Time.deltaTime
        );

        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
        {
            TryDamageTarget(_target);
            Destroy(gameObject);
            
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        if (_alreadyHit.Contains(damageable)) return;

        if (_ownerPlayerInfo != null && other.transform.IsChildOf(_ownerPlayerInfo.transform))
            return;

        _alreadyHit.Add(damageable);

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(
            _ownerPlayerInfo.GetFireBallDamage(),
            transform.position,
            _ownerPlayerInfo != null ? _ownerPlayerInfo.gameObject : null
        );

        damageable.TakeDamage(damageInfo);

        Debug.Log("FireBall hit target");
        Destroy(gameObject);
    }

    private void TryDamageTarget(Transform target)
    {
        IDamageable damageable = target.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        if (_alreadyHit.Contains(damageable)) return;

        _alreadyHit.Add(damageable);

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(
            _ownerPlayerInfo.GetFireBallDamage(),
            transform.position,
            _ownerPlayerInfo != null ? _ownerPlayerInfo.gameObject : null
        );

        damageable.TakeDamage(damageInfo);

        Debug.Log("FireBall hit target");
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
    
    
}