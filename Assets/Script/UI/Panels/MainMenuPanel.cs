using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class MainMenuPanel : BasePanel
{
    public override string PanelId => "main-menu";

    private Button _btnPlay;
    private Button _btnContinue;
    private Button _btnRestart;

    private VisualElement _container;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _container   = root.Q<VisualElement>("container");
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

        root.Q<Button>("btn-avatar").clicked   += () => { UIManager.Instance.ShowPanel("avatar"); MenuMusic.Instance.PlayClick(); };
        root.Q<Button>("btn-settings").clicked += () => UIManager.Instance.ShowPanel("settings");
        root.Q<Button>("btn-exit").clicked     += () => Application.Quit();

        RegisterButtonAnimations(root);
    }

    protected override IEnumerator OnShow()
    {
        // RefreshButtons first – before any yield.
        RefreshButtons();

        var root = GetComponent<UIDocument>().rootVisualElement;
        if (_container == null) yield break;

        // Initial container state.
        _container.style.opacity = 0f;
        UIAnimator.SetTranslate(_container, new Vector2(-120f, 0f));

        // Collect visible buttons for stagger.
        var buttons = new List<VisualElement>();
        foreach (var btn in root.Query<Button>().ToList())
        {
            if (btn.resolvedStyle.display != DisplayStyle.None)
            {
                btn.style.opacity = 0f;
                UIAnimator.SetTranslate(btn, new Vector2(0f, 25f));
                buttons.Add(btn);
            }
        }

        yield return null; // Let UI Toolkit apply initial states.

        // Container slides from left (Slow In / Slow Out).
        StartCoroutine(UIAnimator.FadeSlideIn(this, _container, new Vector2(-120f, 0f), 0.35f, Ease.OutCubic));

        yield return new WaitForSecondsRealtime(0.12f);

        // Buttons stagger (Overlapping Action – each button runs its own animation).
        yield return UIAnimator.Stagger(this, buttons,
            el => UIAnimator.FadeSlideIn(this, el, new Vector2(0f, 25f), 0.3f, Ease.OutBack),
            delayBetween: 0.07f);
    }

    protected override IEnumerator OnHide()
    {
        if (_container == null) yield break;
        yield return UIAnimator.FadeSlideOut(this, _container, new Vector2(-80f, 0f), 0.22f, Ease.InCubic);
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
