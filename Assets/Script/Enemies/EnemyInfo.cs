using UnityEngine;

public class EnemyInfo : MonoBehaviour
{
    [SerializeField] private int Health = 200;
    
    
    public int GetHealth() { return Health; }

   public void SetHealth(int value) { Health = value; }
}
