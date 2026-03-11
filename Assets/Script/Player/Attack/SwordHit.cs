using UnityEngine;
using UnityEngine.InputSystem;

public class SwordHitbox : MonoBehaviour
{
    private PlayerInfo _playerInfo;


    void Awake()
    {
        _playerInfo = GetComponentInParent<PlayerInfo>();
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (_playerInfo == null) Debug.Log("erreur dans player info");

        if (_playerInfo.GetIsAttacking())
        {
            if (other.CompareTag("Enemy"))
            {
                Debug.Log("Sword hit the cube!");
            }
        }
    }
}