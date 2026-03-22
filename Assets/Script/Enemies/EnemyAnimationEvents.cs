using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    private EnemyHit _enemyHit;

    private void Awake()
    {
        _enemyHit = GetComponentInChildren<EnemyHit>();
    }

    public void AttackHit()
    {
        _enemyHit.StartHitWindow();
    }

    public void StopHit()
    {
        _enemyHit.EndHitWindow();
    }
}