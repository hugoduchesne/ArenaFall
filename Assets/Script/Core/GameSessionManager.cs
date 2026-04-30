using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSessionConfig
{
    public int playerCount        = 1;
    public string player1DeviceId = "keyboard_mouse";
    public string player2DeviceId = "gamepad";
    public Difficulty difficulty  = Difficulty.Normal;
    public string player1AvatarId = "";
    public string player2AvatarId = "";
}

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }

    public GameSessionConfig Config { get; private set; }
    public GameState State { get; private set; } = GameState.None;
    public bool IsRestarting { get; private set; } = false;

    public event System.Action OnPlayersReady;
    public event System.Action OnResumed;
    public event System.Action<GameState> OnStateChanged;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Config = new GameSessionConfig();
    }

    public void ApplyConfig(GameSessionConfig config)
    {
        Config = config;
        Debug.Log($"Config appliquée — {config.playerCount} joueur(s), " +
                  $"P1: {config.player1DeviceId}, " +
                  $"Difficulty: {config.difficulty}");
    }

    public void SetState(GameState state)
    {
        State = state;
        Time.timeScale = state == GameState.Playing ? 1f :
                        state == GameState.None    ? 1f : 0f;
        OnStateChanged?.Invoke(state);
        Debug.Log($"GameState → {state} (timeScale={Time.timeScale})");
    }

    public void HandleFinishedGameSession()
    {
        AudioManager.Instance.StopAllSoundsExceptJingle();
        SetState(GameState.None);
    }

    public void StartGame()
    {
        SetState(GameState.Playing);
        AudioManager.Instance.ResumeAllSounds();
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            var listener = mainCam.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = false;
        }
    }

    public void PauseGame()
    {
        
        AudioManager.Instance.PauseAllAmbientAndJingleSounds();
        if (State == GameState.Playing)
            SetState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused) return;

        if (MenuMusic.Instance != null)
            MenuMusic.Instance.StopMenuMusic();

        AudioManager.Instance.ResumeAllSounds();
        SetState(GameState.Playing);
        OnResumed?.Invoke();
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 0f;
        
        AudioManager.Instance.PauseAllSounds();
        
        if (MenuMusic.Instance != null)
            MenuMusic.Instance.StartMenuMusic();
    }

    public void NotifyPlayersReady()
    {
        OnPlayersReady?.Invoke();
    }

    public void SetRestarting(bool value)
    {
        IsRestarting = value;
    }


}

