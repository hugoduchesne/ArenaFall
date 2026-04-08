using UnityEngine;

[RequireComponent(typeof(PlayerInfo), typeof(DamageFlash))]
public class PlayerHealtManager : MonoBehaviour, IDamageable
{
    private PlayerInfo _playerInfo;
    private DamageFlash _damageFlash;

    private void Awake()
    {
        _playerInfo = GetComponent<PlayerInfo>();
        _damageFlash = GetComponent<DamageFlash>();
        Debug.Log(_damageFlash != null ? "DamageFlash trouvé" : "DamageFlash NULL");
    }
    
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (_playerInfo.IsDead()) return;

        GameLoop.Instance?.NotifyPlayerDamaged();

        int healt = _playerInfo.GetHealth() - damageInfo.damage;
        Debug.Log($"{gameObject.name} healt {healt}");

        _damageFlash?.Flash();

        if (healt <= 0)
        {
            Die();
            return;
        }
        
        _playerInfo.SetHealth(healt);
    }
    
    private void Die()
    {
        _playerInfo.SetHealth(0);
        _playerInfo.SetIsDead(true);
        Debug.Log($"{gameObject.name} died");
        ResetAnimationsOnDeath();
        
        GameLoop.Instance.UnregistryPlayer(gameObject);
    }
    
    private void ResetAnimationsOnDeath()
    {
        Animator animator = GetComponentInChildren<Animator>();
        if (animator == null) return;

        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsMoving", false);
    }
}