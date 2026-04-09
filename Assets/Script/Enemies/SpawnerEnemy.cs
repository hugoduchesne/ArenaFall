using UnityEngine;

public class SpawnerEnemy : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnPoint;

    // Micro-optim: évite de spammer des warnings chaque spawn si mal configuré
    private bool _warnedMissingRefs = false;

    public void SpawnEnemy(Difficulty difficulty)
    {
        if (enemyPrefab == null || spawnPoint == null)
        {
            if (!_warnedMissingRefs)
            {
                Debug.LogWarning($"{name} : enemyPrefab ou spawnPoint est null.");
                _warnedMissingRefs = true;
            }
            return;
        }

        // Le vrai spike vient d'ici (Instantiate). Le lissage est géré dans GameLoop.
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