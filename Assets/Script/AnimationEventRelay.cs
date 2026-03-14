using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    private PlayerAttacks _playerAttacks;

    private void Awake()
    {
        _playerAttacks = GetComponentInParent<PlayerAttacks>();
    }

    public void EndAttack()
    {
        if (_playerAttacks != null)
        {
            _playerAttacks.EndAttack();
        }
    }


    public void StartAttack()
    {
        if (_playerAttacks != null)
        {
            _playerAttacks.StartAttack();
        }
    }
}