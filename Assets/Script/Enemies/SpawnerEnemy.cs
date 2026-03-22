using UnityEngine;

public class SpawnerEnemy : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnPoint;

    public void SpawnEnemy(Difficulty difficulty)
    {
        if (enemyPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning($"{name} : enemyPrefab ou spawnPoint est null.");
            return;
        }

        GameObject enemy = Instantiate(enemyPrefab, spawnPoint.position, spawnPoint.rotation);

        if (GameLoop.Instance != null)
        {
            enemy.transform.SetParent(GameLoop.Instance.transform);
            GameLoop.Instance.RegistryEnemy(enemy);
        }

        EnemyDifficulty enemyDifficulty = enemy.GetComponent<EnemyDifficulty>();
        if (enemyDifficulty != null)
        {
            enemyDifficulty.ApplyDifficulty(difficulty);
        }
        else
        {
            Debug.LogWarning($"{enemy.name} n'a pas de composant EnemyDifficulty.");
        }
    }
}