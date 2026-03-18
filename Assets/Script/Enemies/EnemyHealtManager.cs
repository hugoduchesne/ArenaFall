
using UnityEngine;


[RequireComponent(typeof(EnemyInfo))]
public class EnemyHealtManager : MonoBehaviour, IDamageable
{
    private EnemyInfo _enemyInfo;
    
    void Awake()
    {
        _enemyInfo = GetComponent<EnemyInfo>();
    }
    
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (_enemyInfo.IsDead()) return;
        int healt = _enemyInfo.GetHealth() - damageInfo.damage;
        if (healt <= 0)
        {
            Die();
            return;
        }
        
        _enemyInfo.SetHealth(healt);

        Debug.Log($"Enemy took {damageInfo.damage} damage from {damageInfo.attacker.name}");
    }
    
    
    private void Die()
    {
        _enemyInfo.SetHealth(0);
        _enemyInfo.SetIsDead(true);
        gameObject.layer = LayerMask.NameToLayer("DeadEnemy");
        DisableColliders();

        var behaviorAgent = GetComponent<Unity.Behavior.BehaviorGraphAgent>();
        if (behaviorAgent != null)
            behaviorAgent.enabled = false;

        Debug.Log($"{gameObject.name} died");
    }
    
    private void DisableColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();

        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
    }
    
}
