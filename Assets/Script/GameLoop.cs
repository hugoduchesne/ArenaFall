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

    public event System.Action<int, int> OnWaveChanged;

    private List<GameObject> _enemies = new List<GameObject>();
    private List<GameObject> _player = new List<GameObject>();
    private int _currentRound;
    private bool _isTransitioning = false; //lock au cas ou bug
    private GameLoopSound _gameLoopSound;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        difficulty = GameSessionManager.Instance.Config.difficulty;
        _currentRound = 1;

        if (spawners.Count == 0)
        {
            spawners.AddRange(FindObjectsByType<SpawnerEnemy>(FindObjectsSortMode.None));
        }
        
        _gameLoopSound = GetComponent<GameLoopSound>();
    }

    private void Start()
    {
        StartCoroutine(StartWithDelay());
    }

    private IEnumerator StartWithDelay()
    {
        // Attendre un frame pour que tous les autres Start() s'exécutent
        yield return null;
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
        // Vérifier si tous les joueurs sont morts
        bool allDead = true;
        foreach (var p in _player)
        {
            if (p == null) continue;
            var info = p.GetComponent<PlayerInfo>();
            if (info != null && !info.IsDead())
            {
                allDead = false;
                break;
            }
        }

        if (allDead)
            TriggerGameOver();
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
        OnWaveChanged?.Invoke(_currentRound, maxNumberOfRounds);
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
        _gameLoopSound.HandleMusicForRound(_currentRound);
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
        Debug.Log("Game Over — Victory !");
        ShowGameOverUI(victory: true);
    }

    public void TriggerGameOver()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;
        ShowGameOverUI(victory: false);
    }

    private void ShowGameOverUI(bool victory)
    {
        GameSessionManager.Instance.SetState(GameState.GameOver);

        var panel = UIManager.Instance.GetPanel("game-over") as GameOverPanel;
        if (panel != null) panel.Setup(victory);

        UIManager.Instance.ShowPanel("game-over");
    }
}
