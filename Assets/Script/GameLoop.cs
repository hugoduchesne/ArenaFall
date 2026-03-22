using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class GameLoop : MonoBehaviour
{
    [SerializeField] private int maxNumberOfRounds = 3;
    [SerializeField] private List<SpawnerEnemy> spawners = new List<SpawnerEnemy>();
    [SerializeField] private int baseEnemiesPerRound = 4;
    [SerializeField] private Difficulty difficulty = Difficulty.Normal;
    [SerializeField] private float timeBetweenRounds = 3f;

    public static GameLoop Instance;
    
    private List<GameObject> _enemies = new List<GameObject>();
    private List<GameObject> _player = new List<GameObject>();
    private int _currentRound;
    private bool _isTransitioning = false; //lock au cas ou bug
    

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        _currentRound = 1;
        
        if (spawners.Count == 0)
        {
            spawners.AddRange(FindObjectsByType<SpawnerEnemy>(FindObjectsSortMode.None));
        }
        
    }

    private void Start()
    {
        StartRound();
    }

    public void RegistryPlayer(GameObject player)
    {
        if (player != null && !_player.Contains(player))
        {
            _player.Add(player);
        }
    }

    public void UnregistryPlayer(GameObject player)
    {
        //Pourrait afficher UI ici de mort d'un joueur
        //ne jamais remove un player de la liste
    }
    
    
    public void RegistryEnemy(GameObject e)
    {
        _enemies.Add(e);
    }
    
    public void UnregistryEnemy(GameObject e)
    {
        _enemies.Remove(e);
        if (_enemies.Count == 0 && !_isTransitioning)
        {
            _isTransitioning = true;
            StartCoroutine(NextRoundRoutine());
        }
    }
    
    private IEnumerator NextRoundRoutine()
    {
        Debug.Log("Round terminé !");
        
        ShowRoundEndUI();

        yield return new WaitForSeconds(timeBetweenRounds);
        
        HideRoundEndUI();
        

        foreach (GameObject player in _player)
        {
            if (player == null) continue;
            
            PlayerInfo playerInfo = player.GetComponent<PlayerInfo>();
            PlayerRespawn playerRespawn = player.GetComponent<PlayerRespawn>();
            if (playerRespawn != null && playerInfo != null && playerInfo.IsDead())
            {
                playerRespawn.Respawn();
            }
        }

        StartNextRound();
        _isTransitioning = false;
    }
    
    private void ShowRoundEndUI()
    {
        // met tes choses de ui icite
        Debug.Log("Afficher UI de fin de round");
    }

    private void HideRoundEndUI()
    {
        // hide tes choses de ui icite
        Debug.Log("Cacher UI");
    }
    
    
    private void StartRound()
    {

        Debug.Log($"Round {_currentRound} started with {baseEnemiesPerRound} enemies.");

        SpawnEnemies(baseEnemiesPerRound);
    }

    private void StartNextRound()
    {
        if (_currentRound + 1 > maxNumberOfRounds)
        {
            EndGameLoop();
            return;
        }
        
        ++_currentRound;
        StartRound();
        
        
    }
    
    private void SpawnEnemies(int amount)
    {
        if (spawners.Count == 0)
        {
            Debug.LogWarning("Aucun SpawnerEnemy trouvé dans GameLoop.");
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            SpawnerEnemy chosenSpawner = spawners[Random.Range(0, spawners.Count)];
            chosenSpawner.SpawnEnemy(difficulty);
        }
    }

    private void EndGameLoop()
    {
        Debug.Log("Game Over");
    }
}
