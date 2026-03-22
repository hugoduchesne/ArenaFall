using UnityEngine;

public class EnemyDifficulty : MonoBehaviour
{
    [SerializeField] private EnemyInfo enemyInfo;

    private void Awake()
    {
        if (enemyInfo == null)
            enemyInfo = GetComponent<EnemyInfo>();
    }

    public void ApplyDifficulty(Difficulty difficulty)
    {
        if (enemyInfo == null)
        {
            Debug.LogWarning($"{name} n'a pas de EnemyInfo.");
            return;
        }

        switch (difficulty)
        {
            case Difficulty.Easy:
                enemyInfo.SetHealth(75);
                enemyInfo.SetDamage(5);
                enemyInfo.SetDetectionRange(10);
                break;

            case Difficulty.Normal:
                enemyInfo.SetHealth(100);
                enemyInfo.SetDamage(10);
                enemyInfo.SetDetectionRange(12);
                break;

            case Difficulty.Hard:
                enemyInfo.SetHealth(150);
                enemyInfo.SetDamage(20);
                enemyInfo.SetDetectionRange(15);
                break;
        }
    }
}