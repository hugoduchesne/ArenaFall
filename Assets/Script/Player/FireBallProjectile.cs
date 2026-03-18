using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
public class FireBallProjectile : NetworkBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private LayerMask enemyLayerMask;
    

    private PlayerInfo _ownerPlayerInfo;
    private Transform _target;
    private SphereCollider _collider;

    private readonly HashSet<IDamageable> _alreadyHit = new();

    private void Awake()
    {
        _collider = GetComponent<SphereCollider>();
    }

    public void Initialize(Transform target, PlayerInfo ownerPlayerInfo)
    {
        _target = target;
        _ownerPlayerInfo = ownerPlayerInfo;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            Invoke(nameof(DespawnProjectile), lifetime);
        }
    }

    private void Update()
    {
        if (!IsServer) return;

        if (_target == null)
        {
            DespawnProjectile();
            return;
        }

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
            DespawnProjectile();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        if (_ownerPlayerInfo != null && other.transform.IsChildOf(_ownerPlayerInfo.transform))
            return;
        
        bool isEnemy = (enemyLayerMask.value & (1 << other.gameObject.layer)) != 0;
        
        if (!isEnemy)
        {
            DespawnProjectile();
            return;
        }

        if (TryDamage(other.transform))
        {
            DespawnProjectile();
        }
    }

    private bool TryDamage(Transform targetTransform)
    {
        IDamageable damageable = targetTransform.GetComponentInParent<IDamageable>();
        if (damageable == null) return false;

        if (_alreadyHit.Contains(damageable)) return false;

        _alreadyHit.Add(damageable);

        int damage = _ownerPlayerInfo != null ? _ownerPlayerInfo.GetFireBallDamage() : 0;
        GameObject attacker = _ownerPlayerInfo != null ? _ownerPlayerInfo.gameObject : null;

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(
            damage,
            transform.position,
            attacker
        );

        damageable.TakeDamage(damageInfo);

        Debug.Log("FireBall hit target");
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

    private void DespawnProjectile()
    {
        if (!IsServer) return;

        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn(true);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}