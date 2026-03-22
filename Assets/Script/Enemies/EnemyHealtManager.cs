
using UnityEngine;


[RequireComponent(typeof(EnemyInfo),typeof(DamageFlash))]
public class EnemyHealtManager : MonoBehaviour, IDamageable
{
    [SerializeField] private GameObject _lastThreat;
    [SerializeField] private float timeBetweenThreats = 10f;
    private EnemyInfo _enemyInfo;
    private float _timeSinceLastThreat;
    
    void Awake()
    {
        _enemyInfo = GetComponent<EnemyInfo>();
    }
    
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (_enemyInfo.IsDead()) return;
        int healt = _enemyInfo.GetHealth() - damageInfo.damage;
        
        GetComponent<DamageFlash>()?.Flash();
        if (healt <= 0)
        {
            Die();
            return;
        }
        
        _enemyInfo.SetHealth(healt);
        HandleThreat(damageInfo);
    }

    private void HandleThreat(DamageInfo damageInfo)
    {
        if (_lastThreat == null || Time.time - _timeSinceLastThreat >= timeBetweenThreats)
        {
            _lastThreat = damageInfo.attacker;
            _timeSinceLastThreat = Time.time;
        }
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
        GameLoop.Instance.UnregistryEnemy(gameObject);
        Destroy(gameObject);
    }
    
    private void DisableColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();

        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
    }
    
    public GameObject GetCurrentThreat()
    {
        return _lastThreat;
    }
    
}
