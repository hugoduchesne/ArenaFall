using UnityEngine;

[RequireComponent(typeof(PlayerInfo))]
public class PlayerRespawn : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator animator;

    private PlayerInfo _playerInfo;
    private Rigidbody _rb;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;

    private void Awake()
    {
        _playerInfo = GetComponent<PlayerInfo>();
        _rb = GetComponent<Rigidbody>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void SetSpawnPoint(Vector3 position, Quaternion rotation)
    {
        _spawnPosition = position;
        _spawnRotation = rotation;
    }

    public void Respawn()
    {
        transform.position = _spawnPosition;
        transform.rotation = _spawnRotation;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        _playerInfo.SetHealth(_playerInfo.GetMaxHealth());
        _playerInfo.SetIsDead(false);

        ResetAnimator();
    }

    private void ResetAnimator()
    {
        if (animator == null) return;

        animator.Rebind();
        animator.Update(0f);
    }
}