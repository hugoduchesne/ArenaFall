using Unity.Netcode;
using UnityEngine;

public class PlayerInfo : NetworkBehaviour
{
    [SerializeField] private bool IsAttacking = false;
    [SerializeField] private int Health = 100;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private static int comboDamage = 50;
    [SerializeField] private static int fireBallDamage = 5;
    

    public bool GetIsAttacking()
    {
        return IsAttacking;
    }

    public void SetIsAttacking(bool value)
    {
        IsAttacking = value;
    }

    public float GetSpeed()
    {
        return speed;
    }

    public float GetRotationSpeed()
    {
        return rotationSpeed;
    }
    
    public int GetComboDamage()
    {
        return comboDamage;
    }

    public int GetFireBallDamage()
    {
        return fireBallDamage;
    }

    public int GetHealth()
    {
        return Health;
    }
    
    
}
