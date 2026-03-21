using UnityEngine;

[RequireComponent(typeof(PlayerInfo))]
public class PlayerHealtManager : MonoBehaviour, IDamageable
{
    private PlayerInfo _playerInfo;

    private void Awake()
    {
        _playerInfo = GetComponent<PlayerInfo>();
    }
    
    public void TakeDamage(DamageInfo damageInfo)
    {
        if (_playerInfo.IsDead()) return;
        int healt = _playerInfo.GetHealth() - damageInfo.damage;
        Debug.Log($"{gameObject.name} healt {healt}");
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
        // Ajouter dead screen UI
        Debug.Log($"{gameObject.name} died");
    }
    
    
}
