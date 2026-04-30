using UnityEngine;

[RequireComponent(typeof(PlayerInfo))]
[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerActionSound))]
public class PlayerMovement : MonoBehaviour
{
    private PlayerInputController _input;
    private Animator _animator;
    private PlayerInfo _playerInfo;
    private Rigidbody _rb;
    private PlayerActionSound _sound;

    [SerializeField] private Transform visual;

    private Vector2 _lastMoveDirection = Vector2.down;

    private static readonly int HashIsMoving = Animator.StringToHash("IsMoving");
    private static readonly int HashSpeed    = Animator.StringToHash("Speed");
    private static readonly int HashX        = Animator.StringToHash("x");
    private static readonly int HashY        = Animator.StringToHash("y");

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _animator = GetComponentInChildren<Animator>();
        _playerInfo = GetComponent<PlayerInfo>();
        _rb = GetComponent<Rigidbody>();
        _sound = GetComponent<PlayerActionSound>();

        var avatarManager = GetComponent<AvatarManager>();
        if (avatarManager != null)
        {
            avatarManager.OnAnimatorChanged += anim => _animator = anim;
            avatarManager.OnVisualChanged   += vis  => visual    = vis;
        }
    }

    private void Update()
    {
        if (_playerInfo.IsDead() || GameSessionManager.Instance.State != GameState.Playing) return;
        HandleMovement();
    }

    private void HandleMovement()
    {
        if (_playerInfo.GetIsAttacking())
        {
            UpdateAnimator(false, _lastMoveDirection);
            return;
        }

        Vector2 input = _input.GetMove();
        bool isMoving = input.sqrMagnitude > 0.0001f;

        if (isMoving)
        {
            Vector2 moveDirection = input.normalized;
            _lastMoveDirection = moveDirection;

            Vector3 worldDirection = new Vector3(moveDirection.x, 0f, moveDirection.y);

            _rb.MovePosition(_rb.position + _playerInfo.GetSpeed() * Time.deltaTime * worldDirection);

            RotateVisual(worldDirection);
        }
        _sound.HandleRunningSound(isMoving, _playerInfo.IsDead());
        UpdateAnimator(isMoving, input);
    }

    private void RotateVisual(Vector3 worldDirection)
    {
        if (visual == null) return;

        Quaternion targetRotation = Quaternion.LookRotation(worldDirection);
        visual.rotation = Quaternion.Slerp(
            visual.rotation,
            targetRotation,
            _playerInfo.GetRotationSpeed() * Time.deltaTime
        );
    }

    private void UpdateAnimator(bool isMoving, Vector2 input)
    {
        if (_animator == null) return;

        _animator.SetBool(HashIsMoving, isMoving);
        _animator.SetFloat(HashSpeed, isMoving ? 1f : 0f);

        Vector2 target = isMoving ? input.normalized : _lastMoveDirection;
        _animator.SetFloat(HashX, target.x, 0.08f, Time.deltaTime);
        _animator.SetFloat(HashY, target.y, 0.08f, Time.deltaTime);
    }
}
