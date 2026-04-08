using UnityEngine;
using System.Collections.Generic;

public class EnemyHit : MonoBehaviour
{ 
    
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private Collider weaponCollider;
    
    private EnemyInfo  _enemyInfo;
    private HashSet<IDamageable> _alreadyHit;
    private EnemyActionSound  _soundSetting;
    
    private void Awake()
    {
        _enemyInfo = GetComponentInParent<EnemyInfo>();
        _alreadyHit = new HashSet<IDamageable>();
        if (weaponCollider == null)
            weaponCollider = GetComponent<Collider>();
        weaponCollider.enabled = false;
        _soundSetting = GetComponentInParent<EnemyActionSound>();

    }
    
    public void StartHitWindow()
    {
        Debug.Log("Hit window start");
        _alreadyHit.Clear();
        _enemyInfo.SetIsAttacking(true);
        weaponCollider.enabled = true;
    }
    
    
    public void EndHitWindow()
    {
        _enemyInfo.SetIsAttacking(false);
        weaponCollider.enabled = false;
        Debug.Log("Hit window end");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_enemyInfo.IsAttacking())
            return;
        if ((playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;
        
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
            return;

        if (_alreadyHit.Contains(damageable))
            return;
        

        _alreadyHit.Add(damageable);

        DamageInfo damageInfo = DamageInfo.NewDamageInfo(
            _enemyInfo.GetDamage(),
            transform.position,
            _enemyInfo.gameObject);

        damageable.TakeDamage(damageInfo);
        
        _soundSetting.HandleAxeHitSound();
        

        Debug.Log("Axe hit Player");
    }
}
