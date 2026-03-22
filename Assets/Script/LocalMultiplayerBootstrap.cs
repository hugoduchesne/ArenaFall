using UnityEngine;

public class LocalMultiplayerBootstrap : MonoBehaviour
{
    [Header("Players")]
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] [Range(1, 2)] private int playerCount = 2;

    [Header("Spawn Points")]
    [SerializeField] private Vector3 player1SpawnPosition;
    [SerializeField] private Vector3 player2SpawnPosition;

    private void Start()
    {
        SpawnPlayers();
    }

    public int getPlayerCount()
    {
        return playerCount;
    }

    private void SpawnPlayers()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Player prefab is missing.");
            return;
        }

        Quaternion rotation = Quaternion.identity;

        if (playerCount >= 1)
        {
            GameObject p1 = Instantiate(playerPrefab, player1SpawnPosition, rotation);
            SetupPlayerCamera(p1, 1, playerCount);

            PlayerRespawn respawn1 = p1.GetComponent<PlayerRespawn>();
            if (respawn1 != null)
                respawn1.SetSpawnPoint(player1SpawnPosition, rotation);

            GameLoop.Instance?.RegistryPlayer(p1);
        }

        if (playerCount >= 2)
        {
            GameObject p2 = Instantiate(playerPrefab, player2SpawnPosition, rotation);
            SetupPlayerCamera(p2, 2, playerCount);

            PlayerRespawn respawn2 = p2.GetComponent<PlayerRespawn>();
            if (respawn2 != null)
                respawn2.SetSpawnPoint(player2SpawnPosition, rotation);

            GameLoop.Instance?.RegistryPlayer(p2);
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
                cam.rect = new Rect(0f, 0f, 0.5f, 1f);
            else
                cam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        }
    }
}