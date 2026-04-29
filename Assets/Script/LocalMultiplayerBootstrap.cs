using UnityEngine;
using UnityEngine.SceneManagement;

public class LocalMultiplayerBootstrap : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Spawn Points")]
    [SerializeField] private Vector3 player1SpawnPosition;
    [SerializeField] private Vector3 player2SpawnPosition;

    private Scene _arenaScene;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Start()
    {
        var config = GameSessionManager.Instance.Config;
        SpawnPlayers(config);
        GameSessionManager.Instance.NotifyPlayersReady();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Arena")
            return;

        _arenaScene = scene;

        // Désactive tous les AudioListener qui ne sont pas dans Arena (ex: celui de Bootstrap)
        DisableAudioListenersNotInScene(_arenaScene);
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (scene.name != "Arena")
            return;

        // Optionnel: si Arena est déchargée (retour menu), on peut réactiver les listeners hors Arena
        EnableAudioListenersNotInScene(scene);

        _arenaScene = default;
    }

    private void DisableAudioListenersNotInScene(Scene allowedScene)
    {
        var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        foreach (var l in listeners)
        {
            if (l == null) continue;

            // Si le listener n'est pas dans la scène Arena -> on le coupe
            if (l.gameObject.scene != allowedScene)
                l.enabled = false;
        }
    }

    private void EnableAudioListenersNotInScene(Scene excludedScene)
    {
        var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        foreach (var l in listeners)
        {
            if (l == null) continue;

            // Si le listener n'est pas dans l'ancienne scène Arena -> on le remet
            if (l.gameObject.scene != excludedScene)
                l.enabled = true;
        }
    }

    private void SetActiveCamera()
    {
        var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            if (cam.CompareTag("MainCamera"))
            {
                cam.gameObject.SetActive(true);
                break;
            }
        }
    }

    private void SpawnPlayers(GameSessionConfig config)
    {
        if (playerPrefab == null) { Debug.LogError("Player prefab manquant."); return; }

        Quaternion rot = Quaternion.identity;

        var p1 = Instantiate(playerPrefab, player1SpawnPosition, rot);
        p1.GetComponent<PlayerInputController>()
            .Initialize("player1", config.playerCount == 1 ? "any" : config.player1DeviceId);
        SetupPlayerCamera(p1, 1, config.playerCount);

        PlayerRespawn respawn1 = p1.GetComponent<PlayerRespawn>();
        if (respawn1 != null)
            respawn1.SetSpawnPoint(player1SpawnPosition, rot);

        GameLoop.Instance?.RegistryPlayer(p1);

        if (config.playerCount >= 2)
        {
            var p2 = Instantiate(playerPrefab, player2SpawnPosition, rot);
            var avatarManager2 = p2.GetComponent<AvatarManager>();
            if (avatarManager2 != null) avatarManager2.SetPlayerIndex(1);
            p2.GetComponent<PlayerInputController>()
              .Initialize("player2", config.player2DeviceId);
            SetupPlayerCamera(p2, 2, config.playerCount);

            // Désactiver l'AudioListener du joueur 2 (1 seul listener pour éviter le warning Unity)
            var listener = p2.GetComponentInChildren<AudioListener>();
            if (listener != null) listener.enabled = false;

            PlayerRespawn respawn2 = p2.GetComponent<PlayerRespawn>();
            if (respawn2 != null)
                respawn2.SetSpawnPoint(player2SpawnPosition, rot);

            GameLoop.Instance?.RegistryPlayer(p2);

            CreateSplitScreenDivider();
        }
    }

    private void SetupPlayerCamera(GameObject player, int playerIndex, int totalPlayers)
    {
        Camera cam = player.GetComponentInChildren<Camera>();

        if (cam == null)
        {
            Debug.LogWarning($"No camera found on player {playerIndex}.");
            return;
        }

        if (totalPlayers == 1)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
        }
        else if (totalPlayers == 2)
        {
            if (playerIndex == 1)
            {
                cam.rect = new Rect(0f, 0f, 0.5f, 1f);
            }
            else
            {
                cam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            }
        }
        
    }

    private void CreateSplitScreenDivider()
    {
        var go = new GameObject("SplitScreenDivider");
        var cam = go.AddComponent<Camera>();

        cam.rect = new Rect(0.499f, 0f, 0.002f, 1f);
        cam.backgroundColor = Color.black;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.cullingMask = 0;
        cam.depth = 10;
    }
}