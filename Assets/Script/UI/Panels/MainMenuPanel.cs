using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class MainMenuPanel : BasePanel
{
    public override string PanelId => "main-menu";

    private Button _btnPlay;
    private Button _btnContinue;
    private Button _btnRestart;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _btnPlay     = root.Q<Button>("btn-play");
        _btnContinue = root.Q<Button>("btn-continue");
        _btnRestart  = root.Q<Button>("btn-restart");

        _btnPlay.clicked     += () =>
        {
            UIManager.Instance.ShowPanel("game-config");
            MenuMusic.Instance.PlayClick();
        };
        _btnContinue.clicked += OnContinue;
        _btnRestart.clicked  += OnRestart;

        root.Q<Button>("btn-settings").clicked += () => UIManager.Instance.ShowPanel("settings");
        root.Q<Button>("btn-exit").clicked     += () => Application.Quit();
    }

    protected override void OnShow()
    {
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool hasSession = GameSessionManager.Instance.State == GameState.Paused;

        _btnPlay.style.display     = hasSession ? DisplayStyle.None : DisplayStyle.Flex;
        _btnContinue.style.display = hasSession ? DisplayStyle.Flex : DisplayStyle.None;
        _btnRestart.style.display  = hasSession ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void OnContinue()
    {
        MenuMusic.Instance.PlayClick();
        var arenaScene = SceneManager.GetSceneByName("Arena");
        if (!arenaScene.isLoaded)
        {
            // Arena a été déchargée, recharger via LoadingPanel
            UIManager.Instance.ShowPanel("loading");
            return;
        }
        if (MenuMusic.Instance != null)
            MenuMusic.Instance.StopMenuMusic();

        GameSessionManager.Instance.ResumeGame();
        UIManager.Instance.HidePanel("main-menu");
        UIManager.Instance.HidePanel("loading");
        SceneManager.SetActiveScene(arenaScene);
    }

    private void OnRestart()
    {
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.SetRestarting(true);
        GameSessionManager.Instance.HandleFinishedGameSession();
        var arenaScene = SceneManager.GetSceneByName("Arena");
        if (arenaScene.isLoaded)
            SceneManager.UnloadSceneAsync("Arena");
        UIManager.Instance.ShowPanel("loading");
    }
}
