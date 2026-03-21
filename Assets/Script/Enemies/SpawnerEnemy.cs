using UnityEngine;
using UnityEngine.Events;

public class SpawnerEnemy : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool spawn;
    
    public UnityEvent OnSpawnEvent;

    private void Update()
    {
        if (spawn)
        {
            spawn = false;
            SpawnEnemy();
        }
    }
    
    private void Awake()
    {
        OnSpawnEvent.AddListener(SpawnEnemy);
    }

    private void SpawnEnemy()
    {
        Instantiate(enemyPrefab, spawnPoint.position, spawnPoint.rotation);
    }
    
    
}