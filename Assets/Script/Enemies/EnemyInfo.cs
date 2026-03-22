using UnityEngine;

public class EnemyInfo : MonoBehaviour
{
    [SerializeField] private int Health = 200;
    [SerializeField] private bool isDead = false;
    [SerializeField] private bool isAttacking = false;
    [SerializeField] private int damage = 10;
    [SerializeField] private int detectionRange = 7;
    
    
    public int GetHealth() { return Health; }

   public void SetHealth(int value) { Health = value; }
   
   public bool IsDead() { return isDead; }
   public void SetIsDead(bool value) { isDead = value; }
   
   public bool IsAttacking() { return isAttacking; }
   public void SetIsAttacking(bool value) { isAttacking = value; }
   
   public int GetDamage() { return damage; }
   
   public void SetDamage(int value) { damage = value; }
   
   public int GetDetectionRange() { return detectionRange; }
   public void SetDetectionRange(int value) { detectionRange = value; }
}
