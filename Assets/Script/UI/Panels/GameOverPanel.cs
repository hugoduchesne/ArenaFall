using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class GameOverPanel : BasePanel
{
    public override string PanelId => "game-over";

    private Label _titleLabel;
    private Label _subtitleLabel;
    private bool _victory;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _titleLabel    = root.Q<Label>("label-title");
        _subtitleLabel = root.Q<Label>("label-subtitle");

        var btnMainMenu = root.Q<Button>("btn-main-menu");
        btnMainMenu.clicked += OnMainMenu;
        AudioManager.Instance.PauseAllAmbientSounds();

        root.schedule.Execute(() =>
        {
            btnMainMenu?.Focus();
        }).StartingIn(50);
    }

    public void Setup(bool victory)
    {
        _victory = victory;
    }

    private void OnMainMenu()
    {
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.HandleFinishedGameSession();
        MenuMusic.Instance.StartMenuMusic();
        Time.timeScale = 1f;
    
        Hide();

        var arenaScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Arena");
        if (arenaScene.isLoaded)
            UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync("Arena");
    }

    protected override void OnShow()
    {
        Time.timeScale = 0f;

        // Appliquer ici — les labels sont garantis initialisés
        if (_titleLabel != null)
            _titleLabel.text = _victory ? "VICTORY!" : "GAME OVER";

        if (_subtitleLabel != null)
            _subtitleLabel.text = _victory ? "You survived all rounds!" : "You have been defeated.";
    }

    protected override void OnHide()
    {
        Time.timeScale = 1f;
    }
}
