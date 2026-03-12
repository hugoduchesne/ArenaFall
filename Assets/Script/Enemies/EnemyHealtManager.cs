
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
        _enemyInfo.SetHealth(_enemyInfo.GetHealth() - damageInfo.damage);

        Debug.Log($"Enemy took {damageInfo.damage} damage from {damageInfo.attacker.name}");

        if (_enemyInfo.GetHealth() <= 0)
        {
            Die();
        }
    }
    
    
    private void Die()
    {
        Debug.Log("Enemy died");
    }
    
}
