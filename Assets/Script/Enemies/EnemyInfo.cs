using UnityEngine;

public class EnemyInfo : MonoBehaviour
{
    [SerializeField] private int Health = 200;
    [SerializeField] private bool isDead = false;
    
    
    public int GetHealth() { return Health; }

   public void SetHealth(int value) { Health = value; }
   
   public bool IsDead() { return isDead; }
   public void SetIsDead(bool value) { isDead = value; }
}
