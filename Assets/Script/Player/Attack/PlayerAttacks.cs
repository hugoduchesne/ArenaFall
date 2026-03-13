using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

[RequireComponent(typeof(PlayerInfo))]
[RequireComponent(typeof(PlayerInputController))]
public class PlayerAttacks : NetworkBehaviour
{
    private PlayerInputController _input;
    private Animator _animator;
    private NetworkAnimator _networkAnimator;
    private PlayerInfo _playerInfo;
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
        _animator = GetComponentInChildren<Animator>();
        _networkAnimator = GetComponent<NetworkAnimator>();
    }
    
    
    
    void Update()
    {
        if (!IsOwner) return;
        
        HandleComboAttack();
    }

    private void HandleComboAttack()
    {
        if (_playerInfo.GetIsAttacking()) return;
        
        if (_input.IsDown(EAction.ComboAttack))
        {
            Debug.Log("Attack start");
            _networkAnimator.SetTrigger(AttackHash);
            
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
