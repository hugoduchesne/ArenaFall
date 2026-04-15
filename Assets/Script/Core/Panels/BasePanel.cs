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
    private readonly Dictionary<VisualElement, Coroutine> _imageTintCoroutines = new();
    private readonly Dictionary<VisualElement, Coroutine> _emberLoopCoroutines = new();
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
    private const float GlowFadeDuration = 0.22f;
    private const float GlowIdleAlpha = 0.08f;
    private const float GlowHotAlpha = 0.95f;
    private const float EmberLoopMinInterval = 0.55f;
    private const float EmberLoopMaxInterval = 1.2f;
    private const float EmberMinDuration = 1.8f;
    private const float EmberMaxDuration = 2.8f;

    protected virtual void Awake()
    {
        UIManager.Instance.RegisterPanel(PanelId, this);
        // Direct deactivation without coroutine – MonoBehaviour is not yet active.
        gameObject.SetActive(false);
    }

    protected virtual void OnDisable()
    {
        if (!Application.isPlaying) return;
        CleanupAnimatedButtonsState();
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
        ResetAnimatedButtonsState();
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
            if (!btn.enabledSelf) return;
            _hoveredButtons.Add(btn);
            ScaleTo(btn, 1.06f, Ease.OutQuad);
            ApplyInteractiveState(btn, animated: true);
        });
        btn.RegisterCallback<FocusInEvent>(_ =>
        {
            if (!btn.enabledSelf) return;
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
            if (!btn.enabledSelf) return;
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
        if (!el.enabledSelf)
        {
            _hoveredButtons.Remove(el);
            _focusedButtons.Remove(el);
            StopEmberLoop(el);
            AnimateGlowTint(el, 0f, animated);

            CancelScaleCoroutine(el);
            CancelFadeCoroutine(el);
            el.style.scale = new StyleScale(new Scale(Vector3.one));
            el.style.opacity = 1f;
            return;
        }

        bool highlighted = IsButtonSelected(el) || _hoveredButtons.Contains(el) || _focusedButtons.Contains(el);
        bool engaged = _hoveredButtons.Contains(el) || _focusedButtons.Contains(el);
        float targetOpacity = IsButtonSelected(el) ? 1f : (highlighted ? HoverOpacity(el) : BaseOpacity(el));
        float targetGlowAlpha = highlighted ? GlowHotAlpha : GlowIdleAlpha;

        if (highlighted)
            StartEmberLoop(el);
        else
            StopEmberLoop(el);

        // Keep scale authoritative from state, so interrupted click/transition never leaves a button shrunken.
        float targetScale = engaged ? 1.06f : 1f;

        if (animated)
        {
            ScaleTo(el, targetScale, Ease.OutQuad);
            FadeTo(el, targetOpacity, Ease.InQuad);
            AnimateGlowTint(el, targetGlowAlpha, true);
            return;
        }

        CancelScaleCoroutine(el);
        UIAnimator.SetScale(el, new Vector2(targetScale, targetScale));
        CancelFadeCoroutine(el);
        el.style.opacity = targetOpacity;
        AnimateGlowTint(el, targetGlowAlpha, false);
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

    private void AnimateGlowTint(VisualElement el, float targetAlpha, bool animated)
    {
        CancelGlowTintCoroutine(el);

        Color from = el.resolvedStyle.unityBackgroundImageTintColor;
        Color to = from;
        to.a = Mathf.Clamp01(targetAlpha);

        if (!animated)
        {
            el.style.unityBackgroundImageTintColor = new StyleColor(to);
            return;
        }

        _imageTintCoroutines[el] = StartCoroutine(AnimateGlowTintCoroutine(el, from, to, GlowFadeDuration));
    }

    private IEnumerator AnimateGlowTintCoroutine(VisualElement el, Color from, Color to, float duration)
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.0001f, duration * UIAnimator.DurationMultiplier);
        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = UIAnimator.Evaluate(Ease.OutCubic, Mathf.Clamp01(elapsed / safeDuration));
            el.style.unityBackgroundImageTintColor = new StyleColor(Color.Lerp(from, to, t));
            yield return null;
        }

        el.style.unityBackgroundImageTintColor = new StyleColor(to);
    }

    private void CancelGlowTintCoroutine(VisualElement el)
    {
        if (_imageTintCoroutines.TryGetValue(el, out var co) && co != null)
            StopCoroutine(co);
        _imageTintCoroutines[el] = null;
    }

    private void StartEmberLoop(VisualElement button)
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
            return;

        if (_emberLoopCoroutines.TryGetValue(button, out var existing) && existing != null)
            return;

        _emberLoopCoroutines[button] = StartCoroutine(EmberLoop(button));
    }

    private void StopEmberLoop(VisualElement button)
    {
        if (_emberLoopCoroutines.TryGetValue(button, out var co) && co != null)
            StopCoroutine(co);
        _emberLoopCoroutines[button] = null;
    }

    private IEnumerator EmberLoop(VisualElement button)
    {
        while (isActiveAndEnabled && gameObject.activeInHierarchy && button.panel != null && button.enabledSelf)
        {
            SpawnEmberBurst(button);
            yield return new WaitForSecondsRealtime(Random.Range(EmberLoopMinInterval, EmberLoopMaxInterval));
        }

        _emberLoopCoroutines[button] = null;
    }

    private void SpawnEmberBurst(VisualElement button)
    {
        var host = button.parent;
        if (host == null)
            return;

        // Sparse, occasional embers: mostly one particle, sometimes two.
        int count = Random.value < 0.8f ? 1 : 2;
        for (int i = 0; i < count; i++)
            StartCoroutine(AnimateSingleEmber(button, host, i * 0.08f));
    }

    private IEnumerator AnimateSingleEmber(VisualElement button, VisualElement host, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (button.panel == null || !button.enabledSelf || host == null || host.panel == null)
            yield break;

        float size = Random.Range(2f, 4f);
        var ember = new VisualElement();
        ember.pickingMode = PickingMode.Ignore;
        ember.style.position = Position.Absolute;
        ember.style.width = size;
        ember.style.height = size;
        ember.style.borderTopLeftRadius = size * 0.5f;
        ember.style.borderTopRightRadius = size * 0.5f;
        ember.style.borderBottomLeftRadius = size * 0.5f;
        ember.style.borderBottomRightRadius = size * 0.5f;

        Color emberColor = Random.value > 0.5f
            ? new Color(1f, 0.72f, 0.28f, 0.95f)
            : new Color(1f, 0.48f, 0.16f, 0.95f);
        ember.style.backgroundColor = new StyleColor(emberColor);

        float startX = button.layout.x + Random.Range(0f, Mathf.Max(1f, button.layout.width - size));
        float startY = button.layout.y - 4f;
        ember.style.left = startX;
        ember.style.top = startY;
        ember.style.opacity = 0.9f;
        host.Add(ember);

        float duration = Random.Range(EmberMinDuration, EmberMaxDuration);
        float rise = Random.Range(14f, 26f);
        float drift = Random.Range(-8f, 8f);
        float elapsed = 0f;

        while (elapsed < duration && ember.panel != null && button.panel != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = UIAnimator.Evaluate(Ease.OutCubic, t);

            float x = startX + drift * eased;
            float y = startY - rise * eased;
            ember.style.left = x;
            ember.style.top = y;
            ember.style.opacity = Mathf.Lerp(0.9f, 0f, t);

            float s = Mathf.Lerp(1f, 0.32f, t);
            ember.style.scale = new StyleScale(new Scale(new Vector3(s, s, 1f)));
            yield return null;
        }

        if (ember.parent != null)
            ember.RemoveFromHierarchy();
    }

    private static bool IsButtonSelected(VisualElement el)
    {
        return el.ClassListContains("btn--active");
    }

    private void ResetAnimatedButtonsState()
    {
        _hoveredButtons.Clear();
        _focusedButtons.Clear();

        foreach (var btn in _animatedButtons)
        {
            if (btn == null) continue;

            CancelScaleCoroutine(btn);
            CancelFadeCoroutine(btn);
            CancelGlowTintCoroutine(btn);
            StopEmberLoop(btn);

            UIAnimator.SetScale(btn, Vector2.one);
            ApplyInteractiveState(btn, animated: false);
        }
    }

    private void CleanupAnimatedButtonsState()
    {
        _hoveredButtons.Clear();
        _focusedButtons.Clear();

        foreach (var btn in _animatedButtons)
        {
            if (btn == null) continue;

            CancelScaleCoroutine(btn);
            CancelFadeCoroutine(btn);
            CancelGlowTintCoroutine(btn);
            StopEmberLoop(btn);

            UIAnimator.SetScale(btn, Vector2.one);
            btn.style.opacity = 1f;
        }
    }

}
