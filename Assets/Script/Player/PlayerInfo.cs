using UnityEngine;

public class PlayerInfo : MonoBehaviour
{
    [SerializeField] private bool IsAttacking = false;
    [SerializeField] private int Health = 100;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private static int comboDamage = 50;
    [SerializeField] private static int fireBallDamage = 5;
    [SerializeField] private bool isDead = false;
    [SerializeField] private AvatarData avatarData;

    private int MaxHealth;

    private void Awake()
    {
        MaxHealth = Health;
    }
    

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

    public void SetHealth(int value)
    {
        Health = value;
    }
    
    public bool IsDead()
    {
        return isDead;
    }
    
    public void SetIsDead(bool value)
    {
        isDead = value;
    }

    public int GetMaxHealth()
    {
        return MaxHealth;
    }

    public AvatarData GetAvatarData() => avatarData;
    public void SetAvatarData(AvatarData data) => avatarData = data;
}
