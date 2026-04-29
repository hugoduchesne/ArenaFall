using UnityEngine;

[RequireComponent(typeof(PlayerInfo))]
[RequireComponent(typeof(PlayerInputController))]
public class PlayerAttacks : MonoBehaviour
{
    private PlayerInputController _input;
    private Animator _animator;
    private PlayerInfo _playerInfo;
    private float _resumeCooldown = 0f;
    private const float ResumeCooldownDuration = 0.5f;
    private float _attackTimer = 0f;
    private const float AttackMaxDuration = 2f;
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _playerInfo = GetComponent<PlayerInfo>();
        _animator = GetComponentInChildren<Animator>();

        var avatarManager = GetComponent<AvatarManager>();
        if (avatarManager != null)
            avatarManager.OnAnimatorChanged += anim => _animator = anim;
    }

    private void Start()
    {
        GameSessionManager.Instance.OnResumed += OnGameResumed;
    }

    private void OnDestroy()
    {
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnResumed -= OnGameResumed;
    }

    private void OnGameResumed()
    {
        _resumeCooldown = ResumeCooldownDuration;
    }

    void Update()
    {
        if (GameSessionManager.Instance.State != GameState.Playing) return;

        if (_resumeCooldown > 0f)
        {
            _resumeCooldown -= Time.deltaTime;
            return;
        }

        if (_playerInfo.IsDead() || GameSessionManager.Instance.State != GameState.Playing) return;

        if (_playerInfo.GetIsAttacking())
        {
            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                Debug.LogWarning("[PlayerAttacks] EndAttack event never fired — force-clearing IsAttacking.");
                _playerInfo.SetIsAttacking(false);
            }
            return;
        }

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
        _attackTimer = AttackMaxDuration;
    }

    public void EndAttack()
    {
        Debug.Log("Attack end");
        _playerInfo.SetIsAttacking(false);
    }
}
