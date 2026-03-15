using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    private HitTarget hitTarget;

    private void Awake()
    {
        hitTarget = GetComponentInParent<HitTarget>();
    }

    public void AttackHit()
    {
        hitTarget.PerformHit();
    }
}