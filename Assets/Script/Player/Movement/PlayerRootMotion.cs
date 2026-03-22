using UnityEngine;

public class PlayerRootMotion : MonoBehaviour
{
    [SerializeField] private Rigidbody playerRb;
    [SerializeField] private Transform visualRoot;

    private Animator _animator;
    private PlayerInfo _playerInfo;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _playerInfo = GetComponentInParent<PlayerInfo>();

        if (playerRb == null)
            playerRb = GetComponentInParent<Rigidbody>();
    }

    private void OnAnimatorMove()
    {
        if (_animator == null || _playerInfo == null || playerRb == null) return;
        if (_playerInfo.IsDead()) return;
        if (!_playerInfo.GetIsAttacking()) return;

        Vector3 delta = _animator.deltaPosition;
        delta.y = 0f;

        playerRb.MovePosition(playerRb.position + delta);

        if (visualRoot != null)
        {
            visualRoot.rotation *= _animator.deltaRotation;
        }
    }
}