using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class PausePanel : BasePanel
{
    public override string PanelId => "pause";

    private VisualElement _overlay;
    private VisualElement _container;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _overlay   = root.Q<VisualElement>("overlay");
        _container = root.Q<VisualElement>("container");

        root.Q<Button>("btn-resume").clicked   += OnResume;
        root.Q<Button>("btn-settings").clicked += OnSettings;
        root.Q<Button>("btn-quit").clicked     += OnQuitToMainMenu;

        RegisterButtonAnimations(root);
    }

    protected override IEnumerator OnShow()
    {
        if (_overlay == null || _container == null) yield break;

        // Initial state: everything invisible.
        _overlay.style.opacity   = 0f;
        _container.style.opacity = 0f;
        UIAnimator.SetTranslate(_container, new Vector2(-200f, 0f));

        yield return null; // Let UI Toolkit apply changes.

        // Phase 1: Fade overlay (Staging – background before menu).
        StartCoroutine(UIAnimator.Fade(_overlay, 0f, 1f, 0.25f, Ease.OutQuad));

        yield return new WaitForSecondsRealtime(0.1f);

        // Phase 2: Container slides from left with overshoot (Anticipation + Follow Through).
        // OutBack gives slight overshoot before settling.
        StartCoroutine(UIAnimator.FadeSlideIn(this, _container, new Vector2(-200f, 0f), 0.35f, Ease.OutBack));

        // Focus btn-resume after animation.
        yield return new WaitForSecondsRealtime(0.15f);
        _container.Q<Button>("btn-resume")?.Focus();
    }

    protected override IEnumerator OnHide()
    {
        if (_overlay == null || _container == null) yield break;

        // Container exits left (Follow Through).
        StartCoroutine(UIAnimator.FadeSlideOut(this, _container, new Vector2(-150f, 0f), 0.2f, Ease.InCubic));

        // Overlay fades slightly after (Overlapping Action).
        yield return new WaitForSecondsRealtime(0.05f);
        yield return UIAnimator.Fade(_overlay, 1f, 0f, 0.2f, Ease.InQuad);
    }

    private void OnResume()
    {
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.ResumeGame();
        UIManager.Instance.HidePanel("pause");
    }

    private void OnSettings()
    {
        MenuMusic.Instance.PlayClick();
        UIManager.Instance.ShowPanel("settings");
    }

    private void OnQuitToMainMenu()
    {
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.QuitToMainMenu();
        UIManager.Instance.HidePanel("pause");
        UIManager.Instance.ShowPanel("main-menu");
    }
}
