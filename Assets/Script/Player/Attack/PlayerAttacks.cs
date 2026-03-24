using UnityEngine;

[RequireComponent(typeof(PlayerInfo))]
[RequireComponent(typeof(PlayerInputController))]
public class PlayerAttacks : MonoBehaviour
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
        if (_playerInfo.IsDead() || GameSessionManager.Instance.State != GameState.Playing) return;
        HandleComboAttack();
    }

    private void HandleComboAttack()
    {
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
