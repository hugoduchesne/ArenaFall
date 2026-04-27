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

    [Header("Dynamic Music")]
    [SerializeField] private float combatMusicHoldDuration = 10f;

    [Header("Spawn Smoothing")]
    [SerializeField] private int enemiesPerFrame = 1;

    [Tooltip("Optionnel: pré-spawn (warmup) au lancement pour charger assets/shaders/anim et réduire les spikes en jeu.")]
    [SerializeField] private int warmupEnemyCount = 12;

    public static GameLoop Instance;

    public event System.Action<int, int> OnWaveChanged;

    private List<GameObject> _enemies = new List<GameObject>();
    private List<GameObject> _player = new List<GameObject>();
    private int _currentRound;
    private bool _isTransitioning = false;
    private GameLoopSound _gameLoopSound;

    private bool _inCombat = false;
    private float _lastPlayerDamagedTime = -999f;

    private Coroutine _spawnCoroutine;

    private enum MusicState
    {
        Calm,
        Tension,
        Combat
    }

    private MusicState _currentMusicState = MusicState.Calm;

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

    private void Update()
    {
        UpdateCombatStatusFromTimer();
        UpdateMusicState();
    }

    private IEnumerator StartWithDelay()
    {
        yield return null;

        if (warmupEnemyCount > 0)
            yield return StartCoroutine(WarmupEnemies(warmupEnemyCount));

        StartRound();
    }

    private IEnumerator WarmupEnemies(int count)
    {
        if (spawners.Count == 0) yield break;

        int spawned = 0;
        while (spawned < count)
        {
            var chosenSpawner = spawners[Random.Range(0, spawners.Count)];
            chosenSpawner.SpawnEnemy(difficulty);
            spawned++;

            yield return null;
        }
    }

    private void UpdateCombatStatusFromTimer()
    {
        if (_inCombat && Time.time - _lastPlayerDamagedTime >= combatMusicHoldDuration)
            _inCombat = false;
    }

    private void UpdateMusicState()
    {
        if (_gameLoopSound == null || _isTransitioning)
            return;

        MusicState targetState;

        if (_inCombat)
            targetState = MusicState.Combat;
        else if (_enemies.Count <= 2)
            targetState = MusicState.Tension;
        else
            targetState = MusicState.Calm;

        if (targetState == _currentMusicState)
            return;

        _currentMusicState = targetState;

        switch (_currentMusicState)
        {
            case MusicState.Calm:
                _gameLoopSound.SetCalmMix();
                break;
            case MusicState.Tension:
                _gameLoopSound.SetTensionMix();
                break;
            case MusicState.Combat:
                _gameLoopSound.SetCombatMix();
                break;
        }
    }

    public void NotifyPlayerDamaged()
    {
        _inCombat = true;
        _lastPlayerDamagedTime = Time.time;
    }

    public void RegistryPlayer(GameObject player)
    {
        if (player != null && !_player.Contains(player))
            _player.Add(player);
    }

    public void UnregistryPlayer(GameObject player)
    {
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
                playerRespawn.Respawn();
        }

        _inCombat = false;
        _lastPlayerDamagedTime = -999f;
        _currentMusicState = MusicState.Calm;

        StartNextRound();

        _isTransitioning = false;
    }

    private void ShowRoundEndUI() => Debug.Log("Afficher UI de fin de round");
    private void HideRoundEndUI() => Debug.Log("Cacher UI");

    private void StartRound()
    {
        Debug.Log($"Round {_currentRound} started with {baseEnemiesPerRound} enemies.");
        OnWaveChanged?.Invoke(_currentRound, maxNumberOfRounds);

        if (_spawnCoroutine != null)
            StopCoroutine(_spawnCoroutine);

        _spawnCoroutine = StartCoroutine(SpawnEnemiesSmoothed(baseEnemiesPerRound));

        if (_gameLoopSound != null)
        {
            _gameLoopSound.SetCalmMix();

            if (_currentRound == 1)
                _gameLoopSound.PlayRoundStartJingle(1);
        }

        _currentMusicState = MusicState.Calm;
    }

    private void StartNextRound()
    {
        if (_currentRound + 1 > maxNumberOfRounds)
        {
            EndGameLoop();
            return;
        }

        ++_currentRound;

        if (_gameLoopSound != null)
        {
            _gameLoopSound.PlayRoundStartJingle(_currentRound);
            _gameLoopSound.HandleMusicForRound(_currentRound);
            _gameLoopSound.SetCalmMix();
        }

        StartRound();
    }

    private IEnumerator SpawnEnemiesSmoothed(int amount)
    {
        if (spawners.Count == 0)
        {
            Debug.LogWarning("Aucun SpawnerEnemy trouvé dans GameLoop.");
            yield break;
        }

        int perFrame = Mathf.Max(1, enemiesPerFrame);
        int spawned = 0;

        while (spawned < amount)
        {
            int batch = Mathf.Min(perFrame, amount - spawned);

            for (int i = 0; i < batch; i++)
            {
                SpawnerEnemy chosenSpawner = spawners[Random.Range(0, spawners.Count)];
                chosenSpawner.SpawnEnemy(difficulty);
                spawned++;
            }

            yield return null;
        }

        _spawnCoroutine = null;
    }

    private void EndGameLoop()
    {
        Debug.Log("Game Over — Victory !");
        if (_gameLoopSound != null) _gameLoopSound.PlayYouWinJingle();
        foreach (GameObject player in _player)
        {
            if (player == null) continue;
            PlayerActionSound playerActionSound = player.GetComponent<PlayerActionSound>();
            if (playerActionSound != null)
                playerActionSound.StopRunningSound();
            
        }
        ShowGameOverUI(victory: true);
    }

    public void TriggerGameOver()
    {
        if (_isTransitioning) return;
        _isTransitioning = true;
        
        Debug.Log("Game Over — Defeat!");
        if (_gameLoopSound != null)
        {
            Debug.Log("Game Over — Defeat final sound!");
            _gameLoopSound.PlayYouLoseJingle();
        }
        ShowGameOverUI(victory: false);
    }

    private void ShowGameOverUI(bool victory)
    {
        GameSessionManager.Instance.SetState(GameState.GameOver);

        var panel = UIManager.Instance.GetPanel("game-over") as GameOverPanel;
        if (panel != null) panel.Setup(victory);

        UIManager.Instance.ShowPanel("game-over");
    }

    public void SetIsInCombat(bool isInCombat)
    {
        _inCombat = isInCombat;
        if (isInCombat) _lastPlayerDamagedTime = Time.time;
    }
}