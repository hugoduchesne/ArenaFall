using System.Collections.Generic;
using UnityEngine;

public class SwordHit : MonoBehaviour
{
    private PlayerInfo _playerInfo;

    private HashSet<IDamageable> _alreadyHit;
    
    private PlayerActionSound  _playerActionSound;

    private void Awake()
    {
        _playerInfo = GetComponentInParent<PlayerInfo>();
        _alreadyHit = new HashSet<IDamageable>();
        _playerActionSound = GetComponentInParent<PlayerActionSound>();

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
        _playerActionSound.HandleSwordHitSound();

        Debug.Log("Sword hit enemy");
    }
}