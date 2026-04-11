using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public abstract class BasePanel : MonoBehaviour
{
    public abstract string PanelId { get; }

    private Coroutine _hideCoroutine;

    // Track scale coroutines per button to cancel them.
    private readonly Dictionary<VisualElement, Coroutine> _scaleCoroutines = new();

    protected virtual void Awake()
    {
        UIManager.Instance.RegisterPanel(PanelId, this);
        // Direct deactivation without coroutine – MonoBehaviour is not yet active.
        gameObject.SetActive(false);
    }

    public virtual void Show()
    {
        // Cancel any ongoing outro to avoid late deactivation.
        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
            _hideCoroutine = null;
        }
        gameObject.SetActive(true);
        StartCoroutine(ShowSequence());
    }

    public virtual void Hide()
    {
        if (!gameObject.activeInHierarchy) return;
        _hideCoroutine = StartCoroutine(HideSequence());
    }

    private IEnumerator ShowSequence()
    {
        yield return OnShow();
    }

    private IEnumerator HideSequence()
    {
        yield return OnHide();
        gameObject.SetActive(false);
        _hideCoroutine = null;
    }

    /// Called when panel becomes visible. Override to run entry animations.
    protected virtual IEnumerator OnShow() { yield break; }

    /// Called when panel hides. GameObject stays active during this to allow exit animations.
    protected virtual IEnumerator OnHide() { yield break; }

    // Button animations (hover / click).

    /// Register hover/click animations on all buttons in a VisualElement. Call from OnEnable() in subclasses.
    protected void RegisterButtonAnimations(VisualElement root)
    {
        foreach (var btn in root.Query<Button>().ToList())
            RegisterSingleButton(btn);
    }

    private void RegisterSingleButton(Button btn)
    {
        // Hover enter / Focus in – scale up (Anticipation).
        btn.RegisterCallback<MouseEnterEvent>(_ => ScaleTo(btn, 1.06f, Ease.OutQuad));
        btn.RegisterCallback<FocusInEvent>(_ =>
        {
            ScaleTo(btn, 1.06f, Ease.OutQuad);
            UISoundPlayer.Instance?.PlayHover();
        });

        // Hover exit / Focus out – return to normal.
        btn.RegisterCallback<MouseLeaveEvent>(_ => ScaleTo(btn, 1f, Ease.OutQuad));
        btn.RegisterCallback<FocusOutEvent>(_ => ScaleTo(btn, 1f, Ease.OutQuad));

        // Click – squash then bounce (Squash & Stretch).
        btn.RegisterCallback<ClickEvent>(_ =>
        {
            CancelScaleCoroutine(btn);
            _scaleCoroutines[btn] = StartCoroutine(UIAnimator.ScalePunch(btn, 0.92f, 0.22f));
            UISoundPlayer.Instance?.PlayClick();
        });
    }

    /// Animate scale to uniform value; cancel previous animation.
    private void ScaleTo(VisualElement el, float target, Ease ease)
    {
        CancelScaleCoroutine(el);
        var from = UIAnimator.GetCurrentScale(el);
        _scaleCoroutines[el] = StartCoroutine(
            UIAnimator.Scale(el, from, new Vector2(target, target), 0.12f, ease));
    }

    private void CancelScaleCoroutine(VisualElement el)
    {
        if (_scaleCoroutines.TryGetValue(el, out var co) && co != null)
            StopCoroutine(co);
        _scaleCoroutines[el] = null;
    }
}
