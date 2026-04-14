using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public enum Ease
{
    Linear,
    InQuad, OutQuad, InOutQuad,
    InCubic, OutCubic, InOutCubic,
    InBack, OutBack, InOutBack,
    InElastic, OutElastic,
    InBounce, OutBounce,
    InExpo, OutExpo
}

/// Animation utility for UI Toolkit using Time.unscaledDeltaTime to work even when Time.timeScale == 0.
public static class UIAnimator
{
    // Global multiplier for UI animation durations (>1 = slower, <1 = faster).
    public static float DurationMultiplier = 1.15f;

    // Easing functions: take t in [0,1] and return a remapped value in [0,1].

    private static float ScaledDuration(float duration)
    {
        return Mathf.Max(0.0001f, duration * DurationMultiplier);
    }

    public static float Evaluate(Ease ease, float t)
    {
        t = Mathf.Clamp01(t);
        switch (ease)
        {
            case Ease.Linear:    return t;

            // Quadratique
            case Ease.InQuad:    return t * t;
            case Ease.OutQuad:   return t * (2f - t);
            case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;

            // Cubique
            case Ease.InCubic:    return t * t * t;
            case Ease.OutCubic:   return 1f - Mathf.Pow(1f - t, 3f);
            case Ease.InOutCubic: return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

            // Back (anticipation / overshoot)
            case Ease.InBack:
            {
                const float s = 1.70158f;
                return t * t * ((s + 1f) * t - s);
            }
            case Ease.OutBack:
            {
                const float s = 1.70158f;
                float t1 = t - 1f;
                return t1 * t1 * ((s + 1f) * t1 + s) + 1f;
            }
            case Ease.InOutBack:
            {
                const float s = 1.70158f * 1.525f;
                return t < 0.5f
                    ? (Mathf.Pow(2f * t, 2f) * ((s + 1f) * (2f * t) - s)) / 2f
                    : (Mathf.Pow(2f * t - 2f, 2f) * ((s + 1f) * (2f * t - 2f) + s) + 2f) / 2f;
            }

            // Elastique (ressort)
            case Ease.InElastic:
            {
                if (t == 0f || t == 1f) return t;
                const float p = 0.3f;
                float t1 = t - 1f;
                return -Mathf.Pow(2f, 10f * t1) * Mathf.Sin((t1 - p / 4f) * (2f * Mathf.PI) / p);
            }
            case Ease.OutElastic:
            {
                if (t == 0f || t == 1f) return t;
                const float p = 0.3f;
                return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t - p / 4f) * (2f * Mathf.PI) / p) + 1f;
            }

            // Bounce
            case Ease.InBounce:  return 1f - EvalOutBounce(1f - t);
            case Ease.OutBounce: return EvalOutBounce(t);

            // Exponentiel
            case Ease.InExpo:  return t == 0f ? 0f : Mathf.Pow(2f, 10f * t - 10f);
            case Ease.OutExpo: return t == 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);

            default: return t;
        }
    }

    private static float EvalOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;
        if (t < 1f / d1)
            return n1 * t * t;
        if (t < 2f / d1)
        {
            t -= 1.5f / d1;
            return n1 * t * t + 0.75f;
        }
        if (t < 2.5f / d1)
        {
            t -= 2.25f / d1;
            return n1 * t * t + 0.9375f;
        }
        t -= 2.625f / d1;
        return n1 * t * t + 0.984375f;
    }

    // Animation primitives.

    /// Animates opacity of a VisualElement from 'from' to 'to'.
    public static IEnumerator Fade(VisualElement el, float from, float to,
        float duration, Ease ease = Ease.OutQuad)
    {
        float scaledDuration = ScaledDuration(duration);
        el.style.opacity = from;
        float elapsed = 0f;
        while (elapsed < scaledDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Evaluate(ease, Mathf.Clamp01(elapsed / scaledDuration));
            el.style.opacity = Mathf.Lerp(from, to, t);
            yield return null;
        }
        el.style.opacity = to;
    }

    /// Animates the translation (pixel offset) of a VisualElement.
    public static IEnumerator Slide(VisualElement el, Vector2 from, Vector2 to,
        float duration, Ease ease = Ease.OutCubic)
    {
        float scaledDuration = ScaledDuration(duration);
        SetTranslate(el, from);
        float elapsed = 0f;
        while (elapsed < scaledDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Evaluate(ease, Mathf.Clamp01(elapsed / scaledDuration));
            Vector2 pos = Vector2.Lerp(from, to, t);
            SetTranslate(el, pos);
            yield return null;
        }
        SetTranslate(el, to);
    }

    /// Animates the scale (size) of a VisualElement.
    public static IEnumerator Scale(VisualElement el, Vector2 from, Vector2 to,
        float duration, Ease ease = Ease.OutBack)
    {
        float scaledDuration = ScaledDuration(duration);
        SetScale(el, from);
        float elapsed = 0f;
        while (elapsed < scaledDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Evaluate(ease, Mathf.Clamp01(elapsed / scaledDuration));
            SetScale(el, Vector2.Lerp(from, to, t));
            yield return null;
        }
        SetScale(el, to);
    }

    /// Animates the text color/tint of a VisualElement.
    public static IEnumerator ColorTint(VisualElement el, Color from, Color to,
        float duration, Ease ease = Ease.OutQuad)
    {
        float scaledDuration = ScaledDuration(duration);
        el.style.color = new StyleColor(from);
        float elapsed = 0f;
        while (elapsed < scaledDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Evaluate(ease, Mathf.Clamp01(elapsed / scaledDuration));
            el.style.color = new StyleColor(Color.Lerp(from, to, t));
            yield return null;
        }
        el.style.color = new StyleColor(to);
    }

    /// Animates the background color/tint of a VisualElement.
    public static IEnumerator BackgroundTint(VisualElement el, Color from, Color to,
        float duration, Ease ease = Ease.OutQuad)
    {
        float scaledDuration = ScaledDuration(duration);
        el.style.backgroundColor = new StyleColor(from);
        float elapsed = 0f;
        while (elapsed < scaledDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Evaluate(ease, Mathf.Clamp01(elapsed / scaledDuration));
            el.style.backgroundColor = new StyleColor(Color.Lerp(from, to, t));
            yield return null;
        }
        el.style.backgroundColor = new StyleColor(to);
    }

    // Composite animations.

    /// Punch effect: element compresses then bounces back. targetScale: compression value (<1 squash, >1 stretch).
    public static IEnumerator ScalePunch(VisualElement el,
        float targetScale = 0.92f, float duration = 0.25f)
    {
        Vector2 current = GetCurrentScale(el);
        float phase1 = duration * 0.4f;
        float phase2 = duration * 0.6f;

        // Compression phase (InBack for anticipation).
        yield return Scale(el, current, new Vector2(targetScale, targetScale), phase1, Ease.InBack);

        // Bounce phase (OutElastic for follow-through).
        yield return Scale(el, new Vector2(targetScale, targetScale), Vector2.one, phase2, Ease.OutElastic);
    }

    /// Fade and slide in a VisualElement simultaneously. Host MonoBehaviour is needed to run slide coroutine in parallel.
    public static IEnumerator FadeSlideIn(MonoBehaviour host, VisualElement el,
        Vector2 slideFrom, float duration, Ease ease = Ease.OutCubic)
    {
        el.style.opacity = 0f;
        SetTranslate(el, slideFrom);
        host.StartCoroutine(Slide(el, slideFrom, Vector2.zero, duration, ease));
        yield return Fade(el, 0f, 1f, duration, ease);
    }

    /// Fade and slide out a VisualElement simultaneously.
    public static IEnumerator FadeSlideOut(MonoBehaviour host, VisualElement el,
        Vector2 slideTo, float duration, Ease ease = Ease.InCubic)
    {
        host.StartCoroutine(Slide(el, Vector2.zero, slideTo, duration, ease));
        yield return Fade(el, 1f, 0f, duration, ease);
    }

    /// Stagger animations of elements with delay between each; all run in parallel for overlapping effect.
    public static IEnumerator Stagger(MonoBehaviour host,
        IList<VisualElement> elements,
        Func<VisualElement, IEnumerator> animFactory,
        float delayBetween = 0.07f)
    {
        foreach (var el in elements)
        {
            host.StartCoroutine(animFactory(el));
            yield return new WaitForSecondsRealtime(delayBetween * DurationMultiplier);
        }
    }

    public static void SetTranslate(VisualElement el, Vector2 pixels)
    {
        el.style.translate = new StyleTranslate(
            new Translate(
                new Length(pixels.x, LengthUnit.Pixel),
                new Length(pixels.y, LengthUnit.Pixel)
            )
        );
    }

    public static void SetScale(VisualElement el, Vector2 s)
    {
        el.style.scale = new StyleScale(new Scale(new Vector3(s.x, s.y, 1f)));
    }

    public static Vector2 GetCurrentScale(VisualElement el)
    {
        var s = el.style.scale.value.value;
        if (s.x == 0f && s.y == 0f) return Vector2.one;
        return new Vector2(s.x, s.y);
    }
}
