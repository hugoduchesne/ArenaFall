using UnityEngine;
using UnityEngine.UIElements;

public class GameOverPanel : BasePanel
{
    public override string PanelId => "game-over";

    private Label _titleLabel;
    private Label _subtitleLabel;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _titleLabel    = root.Q<Label>("label-title");
        _subtitleLabel = root.Q<Label>("label-subtitle");

        var btnMainMenu = root.Q<Button>("btn-main-menu");
        btnMainMenu.clicked += OnMainMenu;

        // Focus automatique sur le bouton quand le panel s'affiche
        root.schedule.Execute(() =>
        {
            btnMainMenu?.Focus();
        }).StartingIn(50);
    }

    public void Setup(bool victory)
    {
        if (_titleLabel != null)
            _titleLabel.text = victory ? "VICTORY!" : "GAME OVER";

        if (_subtitleLabel != null)
            _subtitleLabel.text = victory ? "You survived all rounds!" : "You have been defeated.";
    }

    private void OnMainMenu()
    {
        // Réinitialiser l'état complètement — pas de Continue possible
        GameSessionManager.Instance.SetState(GameState.None);

        var arenaScene = UnityEngine.SceneManagement.SceneManager
            .GetSceneByName("Arena");
        if (arenaScene.isLoaded)
            UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync("Arena");

        UIManager.Instance.GoToRoot("home");
    }

    protected override void OnShow()
    {
        // Geler le jeu
        Time.timeScale = 0f;
    }

    protected override void OnHide()
    {
        Time.timeScale = 1f;
    }
}
