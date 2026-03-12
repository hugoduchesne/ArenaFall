using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PlayerInfo))]
[RequireComponent(typeof(PlayerInputController))]
public class PlayerAttacks : NetworkBehaviour
{
    private PlayerInputController _input;
    private Animator _animator;
    private PlayerInfo _playerInfo;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
        _animator = GetComponentInChildren<Animator>();
    }
    
    
    
    void Update()
    {
        if (!IsOwner) return;
        
        HandleComboAttack();
    }

    private void HandleComboAttack()
    {
        if (_animator == null) return;
        if (_playerInfo.GetIsAttacking()) return;
        
        if (_input.IsDown(EAction.ComboAttack))
        {
            Debug.Log("Attack start");
            _animator.SetTrigger(AttackHash);
            
        }
    }

    public void StartAttack()
    {
        if (_playerInfo.GetIsAttacking()) return;
        
        _playerInfo.SetIsAttacking(true);
    }

    public void EndAttack()
    {
        Debug.Log("Attack end");
        _playerInfo.SetIsAttacking(false);
    }
}
