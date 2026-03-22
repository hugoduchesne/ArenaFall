using UnityEngine;

public enum Difficulty { Normal, Hard }

public class GameSessionConfig
{
    public int playerCount        = 1;
    public string player1DeviceId = "keyboard_mouse";
    public string player2DeviceId = "gamepad";
    public Difficulty difficulty  = Difficulty.Normal;
}

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }

    public GameSessionConfig Config { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Config fraîche à chaque lancement — pas de sauvegarde
        Config = new GameSessionConfig();

        Debug.Log("GameSessionManager chargé ✓");
    }

    public void ApplyConfig(GameSessionConfig config)
    {
        Config = config;
        Debug.Log($"Config appliquée — {config.playerCount} joueur(s), " +
                  $"P1: {config.player1DeviceId}, " +
                  $"Difficulty: {config.difficulty}");
    }
}
