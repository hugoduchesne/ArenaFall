using UnityEngine;

public class LocalMultiplayerBootstrap : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Spawn Points")]
    [SerializeField] private Vector3 player1SpawnPosition;
    [SerializeField] private Vector3 player2SpawnPosition;

    private void Start()
    {
        Debug.Log("[Bootstrap] Start() appelé");
        var config = GameSessionManager.Instance.Config;
        Debug.Log($"[Bootstrap] Config: {config.playerCount} joueurs, P1: {config.player1DeviceId}");
        Debug.Log($"[Bootstrap] playerPrefab: {(playerPrefab != null ? playerPrefab.name : "NULL")}");
        SpawnPlayers(config);
        GameSessionManager.Instance.NotifyPlayersReady();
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

        /*respawn logic pls fix
        PlayerRespawn respawn1 = p1.GetComponent<PlayerRespawn>();
        if (respawn1 != null)
            respawn1.SetSpawnPoint(player1SpawnPosition, rotation);
        */
        GameLoop.Instance?.RegistryPlayer(p1);

        if (config.playerCount >= 2)
        {
            var p2 = Instantiate(playerPrefab, player2SpawnPosition, rot);
            p2.GetComponent<PlayerInputController>()
              .Initialize("player2", config.player2DeviceId);
            SetupPlayerCamera(p2, 2, config.playerCount);

            // Désactiver l'AudioListener du joueur 2
            var listener = p2.GetComponentInChildren<AudioListener>();
            if (listener != null) listener.enabled = false;

            /* --respawn logic pls fix
            PlayerRespawn respawn2 = p2.GetComponent<PlayerRespawn>();
            if (respawn2 != null)
                respawn2.SetSpawnPoint(player2SpawnPosition, rotation);*/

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
                // Haut
                cam.rect = new Rect(0f, 0f, 0.5f, 1f);
            }
            else
            {
                // Bas
                cam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            }
        }

        Debug.Log($"[Camera P{playerIndex}] rect:{cam.rect} active:{cam.gameObject.activeInHierarchy} enabled:{cam.enabled} depth:{cam.depth}");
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
