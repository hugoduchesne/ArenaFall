using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class HomePanel : BasePanel
{
    public override string PanelId => "home";

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        var btn = root.Q<Button>("btn-start");

        if (btn == null)
        {
            Debug.LogWarning("btn-start introuvable !");
            return;
        }

        btn.clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            UIManager.Instance.ShowPanel("main-menu");
        };

        RegisterButtonAnimations(root);
    }

    protected override IEnumerator OnShow()
    {
        var root      = GetComponent<UIDocument>().rootVisualElement;
        var container = root.Q<VisualElement>("container");

        if (container == null) yield break;

        // Initial state: invisible, offset downward (Staging).
        container.style.opacity = 0f;
        UIAnimator.SetTranslate(container, new Vector2(0f, 40f));

        // Wait one frame for UI Toolkit to apply initial state.
        yield return null;

        // Entry: slide up and fade (Slow In / Slow Out via OutCubic).
        yield return UIAnimator.FadeSlideIn(this, container, new Vector2(0f, 40f), 0.5f, Ease.OutCubic);
    }

    protected override IEnumerator OnHide()
    {
        var root      = GetComponent<UIDocument>().rootVisualElement;
        var container = root.Q<VisualElement>("container");

        if (container == null) yield break;

        yield return UIAnimator.FadeSlideOut(this, container, new Vector2(0f, 20f), 0.25f, Ease.InQuad);
    }
}
