using System.Collections.Generic;
using UnityEngine;

public class FireBallHit : MonoBehaviour
{
    private PlayerInfo _playerInfo;

    private HashSet<IDamageable> _alreadyHit;

    private void Awake()
    {
        _playerInfo = GetComponentInParent<PlayerInfo>();
        _alreadyHit = new HashSet<IDamageable>();

        if (_playerInfo == null)
        {
            Debug.LogError("PlayerInfo introuvable dans les parents de SwordHitbox.");
        }
    }

    private void Update()
    {
        if (!_playerInfo.GetIsAttacking())
        {
            _alreadyHit.Clear();
        }
    }

    private void OnEnable()
    {
        if (_alreadyHit == null)
            _alreadyHit = new HashSet<IDamageable>();

        _alreadyHit.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log(_alreadyHit);
        if (_playerInfo == null)
        {
            Debug.LogError("Erreur: PlayerInfo est null.");
            return;
        }

        if (!_playerInfo.GetIsAttacking())
            return;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
            return;

        if (_alreadyHit.Contains(damageable))
        {
            Debug.Log(_alreadyHit.Contains(damageable));
            return;
        }

        _alreadyHit.Add(damageable);

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(_playerInfo.GetComboDamage(), transform.position, _playerInfo.gameObject);

        damageable.TakeDamage(damageInfo);

        Debug.Log("Sword hit enemy");
    }
}