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
    [Tooltip("Nombre d'ennemis spawnés par frame. 1 = max lissage (recommandé).")]
    [SerializeField] private int enemiesPerFrame = 1;

    [Tooltip("Optionnel: pré-spawn (warmup) au lancement pour charger assets/shaders/anim et réduire les spikes en jeu.")]
    [SerializeField] private int warmupEnemyCount = 0;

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

        // Warmup optionnel: décale les coûts lourds (Instantiate + Awake/Start + shaders) hors du gameplay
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
        {
            _inCombat = false;
        }
    }

    private void UpdateMusicState()
    {
        if (_gameLoopSound == null || _isTransitioning)
            return;

        MusicState targetState;

        if (_inCombat)
        {
            targetState = MusicState.Combat;
        }
        else if (_enemies.Count <= 2)
        {
            targetState = MusicState.Tension;
        }
        else
        {
            targetState = MusicState.Calm;
        }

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
        {
            _player.Add(player);
        }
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
        // ============================
        // TEST POINT A (début transition)
        // Si tu vois un gros trou AVANT même WaitForSeconds, c'est ici/ailleurs.
        // ============================
        float t0 = Time.realtimeSinceStartup;

        Debug.Log("Round terminé !");
        ShowRoundEndUI();

        float t1 = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] A) After ShowRoundEndUI: {(t1 - t0) * 1000f:F2} ms");

        yield return new WaitForSeconds(timeBetweenRounds);

        // ============================
        // TEST POINT B (juste après l'attente)
        // Normalement ~0ms. Si ça spike ici: autre système en parallèle.
        // ============================
        float t2 = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] B) After WaitForSeconds: {(t2 - t1) * 1000f:F2} ms (ignore si tu as alt-tab / pause)");

        HideRoundEndUI();

        float t3 = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] C) HideRoundEndUI: {(t3 - t2) * 1000f:F2} ms");

        // ============================
        // TEST POINT D (RESPAWN)
        // Très gros suspect: Respawn() peut Instantiate, FindObjects, reset Animator, etc.
        // ============================
        float respawnStart = Time.realtimeSinceStartup;

        int respawnCount = 0;
        foreach (GameObject player in _player)
        {
            if (player == null) continue;

            PlayerInfo playerInfo = player.GetComponent<PlayerInfo>();
            PlayerRespawn playerRespawn = player.GetComponent<PlayerRespawn>();
            if (playerRespawn != null && playerInfo != null && playerInfo.IsDead())
            {
                respawnCount++;
                playerRespawn.Respawn();
            }
        }

        float respawnEnd = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] D) Respawn total: {(respawnEnd - respawnStart) * 1000f:F2} ms (count={respawnCount})");

        _inCombat = false;
        _lastPlayerDamagedTime = -999f;
        _currentMusicState = MusicState.Calm;

        // ============================
        // TEST POINT E (StartNextRound)
        // Ça inclut HandleMusicForRound + StartRound (et donc spawn smoothed)
        // ============================
        float nextRoundStart = Time.realtimeSinceStartup;
        StartNextRound();
        float nextRoundEnd = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] E) StartNextRound(): {(nextRoundEnd - nextRoundStart) * 1000f:F2} ms");

        // ============================
        // TEST POINT F (fin transition)
        // ============================
        _isTransitioning = false;
        float tEnd = Time.realtimeSinceStartup;
        Debug.Log($"[BetweenWaves] F) NextRoundRoutine TOTAL: {(tEnd - t0) * 1000f:F2} ms");
    }

    private void ShowRoundEndUI()
    {
        Debug.Log("Afficher UI de fin de round");
    }

    private void HideRoundEndUI()
    {
        Debug.Log("Cacher UI");
    }

    private void StartRound()
    {
        // ============================
        // TEST POINT G (StartRound)
        // On mesure: HUD event + lancement spawn coroutine + musique
        // ============================
        float t0 = Time.realtimeSinceStartup;

        Debug.Log($"Round {_currentRound} started with {baseEnemiesPerRound} enemies.");
        OnWaveChanged?.Invoke(_currentRound, maxNumberOfRounds);

        float t1 = Time.realtimeSinceStartup;

        if (_spawnCoroutine != null)
            StopCoroutine(_spawnCoroutine);

        _spawnCoroutine = StartCoroutine(SpawnEnemiesSmoothed(baseEnemiesPerRound));

        float t2 = Time.realtimeSinceStartup;

        if (_gameLoopSound != null)
        {
            _gameLoopSound.SetCalmMix();
        }

        float t3 = Time.realtimeSinceStartup;

        _currentMusicState = MusicState.Calm;

        Debug.Log(
            $"[StartRound] HUD event: {(t1 - t0) * 1000f:F2} ms, " +
            $"Start spawn coroutine: {(t2 - t1) * 1000f:F2} ms, " +
            $"Music SetCalmMix: {(t3 - t2) * 1000f:F2} ms"
        );
    }

    private void StartNextRound()
    {
        if (_currentRound + 1 > maxNumberOfRounds)
        {
            EndGameLoop();
            return;
        }

        ++_currentRound;

        // ============================
        // TEST POINT H (music round switch)
        // ============================
        float t0 = Time.realtimeSinceStartup;

        if (_gameLoopSound != null)
        {
            _gameLoopSound.HandleMusicForRound(_currentRound);
            _gameLoopSound.SetCalmMix();
        }

        float t1 = Time.realtimeSinceStartup;
        Debug.Log($"[StartNextRound] Music ops: {(t1 - t0) * 1000f:F2} ms");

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
            // ============================
            // TEST POINT I (spawn batch par frame)
            // Si tu vois un frame qui explose, tu le verras ici.
            // ============================
            float frameStart = Time.realtimeSinceStartup;

            int batch = Mathf.Min(perFrame, amount - spawned);

            for (int i = 0; i < batch; i++)
            {
                SpawnerEnemy chosenSpawner = spawners[Random.Range(0, spawners.Count)];
                chosenSpawner.SpawnEnemy(difficulty);
                spawned++;
            }

            float frameEnd = Time.realtimeSinceStartup;
            Debug.Log($"[SpawnSmoothed] Spawned {batch} this frame, cost: {(frameEnd - frameStart) * 1000f:F2} ms (totalSpawned={spawned}/{amount})");

            yield return null;
        }

        _spawnCoroutine = null;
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

    public void SetIsInCombat(bool isInCombat)
    {
        _inCombat = isInCombat;

        if (isInCombat)
        {
            _lastPlayerDamagedTime = Time.time;
        }
    }
}