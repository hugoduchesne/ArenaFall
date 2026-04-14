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
    // Track opacity coroutines per button to cancel them.
    private readonly Dictionary<VisualElement, Coroutine> _fadeCoroutines = new();
    // Track text/background tint coroutines per button.
    private readonly Dictionary<VisualElement, Coroutine> _textTintCoroutines = new();
    private readonly Dictionary<VisualElement, Coroutine> _bgTintCoroutines = new();
    // Keep each button base opacity to restore on hover/focus exit.
    private readonly Dictionary<VisualElement, float> _baseOpacityByButton = new();
    // Track current interaction state so visuals react even when class changes happen outside events.
    private readonly Dictionary<VisualElement, bool> _selectedStateByButton = new();
    private readonly HashSet<VisualElement> _hoveredButtons = new();
    private readonly HashSet<VisualElement> _focusedButtons = new();
    // Avoid duplicate callback registration when panels are re-enabled.
    private readonly HashSet<Button> _animatedButtons = new();

    private const float ButtonIdleOpacity = 0.82f;
    private const float HoverOpacityBoost = 0.18f;
    private const float ButtonFadeDuration = 0.26f;
    private const float ButtonTintDuration = 0.2f;

    private static readonly Color ActiveBgColor = new(210f / 255f, 140f / 255f, 40f / 255f, 1f);
    private static readonly Color ActiveTextColor = new(15f / 255f, 8f / 255f, 4f / 255f, 1f);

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
        if (!_animatedButtons.Add(btn)) return;

        // Keep the baseline independent from selection so deselection can restore idle visuals.
        float baseOpacity = Mathf.Min(btn.resolvedStyle.opacity, ButtonIdleOpacity);
        _baseOpacityByButton[btn] = baseOpacity;

        _selectedStateByButton[btn] = IsButtonSelected(btn);

        // Apply initial state immediately after registration.
        ApplyInteractiveState(btn, animated: false);

        // Hover enter / Focus in – scale up (Anticipation).
        btn.RegisterCallback<MouseEnterEvent>(_ =>
        {
            _hoveredButtons.Add(btn);
            ScaleTo(btn, 1.06f, Ease.OutQuad);
            ApplyInteractiveState(btn, animated: true);
        });
        btn.RegisterCallback<FocusInEvent>(_ =>
        {
            _focusedButtons.Add(btn);
            ScaleTo(btn, 1.06f, Ease.OutQuad);
            ApplyInteractiveState(btn, animated: true);
        });

        // Hover exit / Focus out – return to normal.
        btn.RegisterCallback<MouseLeaveEvent>(_ =>
        {
            _hoveredButtons.Remove(btn);
            ScaleTo(btn, 1f, Ease.OutQuad);
            ApplyInteractiveState(btn, animated: true);
        });
        btn.RegisterCallback<FocusOutEvent>(_ =>
        {
            _focusedButtons.Remove(btn);
            ScaleTo(btn, 1f, Ease.OutQuad);
            ApplyInteractiveState(btn, animated: true);
        });

        // Click – squash then bounce (Squash & Stretch).
        btn.RegisterCallback<ClickEvent>(_ =>
        {
            CancelScaleCoroutine(btn);
            _scaleCoroutines[btn] = StartCoroutine(UIAnimator.ScalePunch(btn, 0.92f, 0.22f));
            ApplyInteractiveState(btn, animated: true);
        });

        // Detect runtime toggles of btn--active even when no pointer/focus event fires.
        btn.schedule.Execute(() => SyncSelectedState(btn)).Every(80);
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

    /// Animate opacity using UIAnimator.Fade; cancel previous fade animation.
    private void FadeTo(VisualElement el, float target, Ease ease)
    {
        CancelFadeCoroutine(el);
        float from = el.resolvedStyle.opacity;
        _fadeCoroutines[el] = StartCoroutine(
            UIAnimator.Fade(el, from, Mathf.Clamp01(target), ButtonFadeDuration, ease));
    }

    private float BaseOpacity(VisualElement el)
    {
        return _baseOpacityByButton.TryGetValue(el, out var value) ? value : 1f;
    }

    private float HoverOpacity(VisualElement el)
    {
        return Mathf.Clamp01(BaseOpacity(el) + HoverOpacityBoost);
    }

    private void ApplyInteractiveState(VisualElement el, bool animated)
    {
        bool highlighted = IsButtonSelected(el) || _hoveredButtons.Contains(el) || _focusedButtons.Contains(el);
        float targetOpacity = IsButtonSelected(el) ? 1f : (highlighted ? HoverOpacity(el) : BaseOpacity(el));

        if (animated)
        {
            FadeTo(el, targetOpacity, Ease.InQuad);
            TintTo(el, highlighted, Ease.InQuad);
            return;
        }

        CancelFadeCoroutine(el);
        el.style.opacity = targetOpacity;
        ApplyButtonTintImmediate(el, highlighted);
    }

    private void SyncSelectedState(VisualElement el)
    {
        bool selectedNow = IsButtonSelected(el);
        if (_selectedStateByButton.TryGetValue(el, out var selectedBefore) && selectedBefore == selectedNow)
            return;

        _selectedStateByButton[el] = selectedNow;
        ApplyInteractiveState(el, animated: true);
    }

    private void CancelFadeCoroutine(VisualElement el)
    {
        if (_fadeCoroutines.TryGetValue(el, out var co) && co != null)
            StopCoroutine(co);
        _fadeCoroutines[el] = null;
    }

    private void TintTo(VisualElement el, bool highlighted, Ease ease)
    {
        if (!highlighted)
        {
            CancelTextTintCoroutine(el);
            CancelBgTintCoroutine(el);
            // Restore USS-driven visuals (base, :hover, :focus, and class states).
            el.style.color = StyleKeyword.Null;
            el.style.backgroundColor = StyleKeyword.Null;
            return;
        }

        Color fromText = el.resolvedStyle.color;
        Color fromBg = el.resolvedStyle.backgroundColor;

        Color toText = ActiveTextColor;
        Color toBg = ActiveBgColor;

        CancelTextTintCoroutine(el);
        CancelBgTintCoroutine(el);

        _textTintCoroutines[el] = StartCoroutine(
            UIAnimator.ColorTint(el, fromText, toText, ButtonTintDuration, ease));
        _bgTintCoroutines[el] = StartCoroutine(
            UIAnimator.BackgroundTint(el, fromBg, toBg, ButtonTintDuration, ease));
    }

    private void ApplyButtonTintImmediate(VisualElement el, bool highlighted)
    {
        if (highlighted)
        {
            el.style.color = new StyleColor(ActiveTextColor);
            el.style.backgroundColor = new StyleColor(ActiveBgColor);
            return;
        }

        el.style.color = StyleKeyword.Null;
        el.style.backgroundColor = StyleKeyword.Null;
    }

    private static bool IsButtonSelected(VisualElement el)
    {
        return el.ClassListContains("btn--active");
    }

    private void CancelTextTintCoroutine(VisualElement el)
    {
        if (_textTintCoroutines.TryGetValue(el, out var co) && co != null)
            StopCoroutine(co);
        _textTintCoroutines[el] = null;
    }

    private void CancelBgTintCoroutine(VisualElement el)
    {
        if (_bgTintCoroutines.TryGetValue(el, out var co) && co != null)
            StopCoroutine(co);
        _bgTintCoroutines[el] = null;
    }
}
