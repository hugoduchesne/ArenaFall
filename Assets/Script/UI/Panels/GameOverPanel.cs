using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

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
        GameSessionManager.Instance.SetState(GameState.None);
        Time.timeScale = 1f;

        Hide();

        var arenaScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Arena");
        if (arenaScene.isLoaded)
            UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync("Arena");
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
