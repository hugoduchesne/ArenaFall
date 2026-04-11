using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class WaveHUDPanel : MonoBehaviour
{
    private ProgressBar _progressBar;
    private Label _waveAnnouncement;

    [SerializeField] private ParticleSystem waveParticles;

    // Primary theme color (D28C28 = gold/orange).
    private static readonly Color PrimaryColor = new Color(0.82f, 0.55f, 0.16f, 1f);

    private Coroutine _subscribeCoroutine;
    private Coroutine _announcementCoroutine;

    private void Awake()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        _progressBar      = root.Q<ProgressBar>("wave-progress");
        _waveAnnouncement = root.Q<Label>("wave-announcement");

        if (_waveAnnouncement != null)
        {
            _waveAnnouncement.style.opacity = 0f;
            UIAnimator.SetScale(_waveAnnouncement, Vector2.one);
        }
    }

    private void OnEnable()
    {
        _subscribeCoroutine = StartCoroutine(SubscribeWhenReady());
    }

    private void OnDisable()
    {
        if (_subscribeCoroutine != null)
        {
            StopCoroutine(_subscribeCoroutine);
            _subscribeCoroutine = null;
        }

        Unsubscribe();
    }

    private IEnumerator SubscribeWhenReady()
    {
        yield return new WaitUntil(() => GameLoop.Instance != null && GameSessionManager.Instance != null);
        Subscribe();
        _subscribeCoroutine = null;
    }

    private void Subscribe()
    {
        GameLoop.Instance.OnWaveChanged -= OnWaveChanged;
        GameLoop.Instance.OnWaveChanged += OnWaveChanged;

        GameSessionManager.Instance.OnStateChanged -= OnStateChanged;
        GameSessionManager.Instance.OnStateChanged += OnStateChanged;
    }

    private void Unsubscribe()
    {
        if (GameLoop.Instance != null)
            GameLoop.Instance.OnWaveChanged -= OnWaveChanged;

        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnStateChanged -= OnStateChanged;
    }

    private void OnWaveChanged(int current, int total)
    {
        if (_progressBar != null)
        {
            _progressBar.highValue = total;
            // Animate progress bar (Slow In / Slow Out).
            StartCoroutine(AnimateProgressBar(current, total));
        }

        // Play VFX particles.
        waveParticles?.Play();

        // Play wave announcement SFX.
        UISoundPlayer.Instance?.PlayWaveAnnouncement();

        // Cancel previous announcement if still visible.
        if (_announcementCoroutine != null)
            StopCoroutine(_announcementCoroutine);
        _announcementCoroutine = StartCoroutine(ShowWaveAnnouncement(current));

        Debug.Log($"WaveHUDPanel OnWaveChanged called: {current}");
    }

    private IEnumerator AnimateProgressBar(int current, int total)
    {
        if (_progressBar == null) yield break;

        float from = _progressBar.value;
        float to   = current;
        float duration = 0.6f;
        float elapsed  = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = UIAnimator.Evaluate(Ease.OutCubic, Mathf.Clamp01(elapsed / duration));
            _progressBar.value = Mathf.Lerp(from, to, t);
            yield return null;
        }
        _progressBar.value = to;
    }

    private IEnumerator ShowWaveAnnouncement(int wave)
    {
        if (_waveAnnouncement == null) yield break;

        _waveAnnouncement.text = $"WAVE {wave}";
        _waveAnnouncement.style.opacity = 0f;
        _waveAnnouncement.style.color   = new StyleColor(Color.white);
        // Start at large scale (Squash & Stretch for dramatic entrance).
        UIAnimator.SetScale(_waveAnnouncement, new Vector2(1.5f, 1.5f));

        yield return null; // Let UI Toolkit apply initial state.

        // Fade and scale in simultaneously.
        StartCoroutine(UIAnimator.Fade(_waveAnnouncement, 0f, 1f, 0.3f, Ease.OutQuad));
        // Scale down to 1 with OutBack (slight overshoot before settling).
        yield return UIAnimator.Scale(_waveAnnouncement,
            new Vector2(1.5f, 1.5f), Vector2.one, 0.35f, Ease.OutBack);

        // Color pulse: white → gold → white (Secondary Action).
        StartCoroutine(UIAnimator.ColorTint(_waveAnnouncement,
            Color.white, PrimaryColor, 0.4f, Ease.InOutQuad));

        yield return new WaitForSecondsRealtime(1.2f);

        // Scale out and fade (Follow Through as announcement leaves with momentum).
        StartCoroutine(UIAnimator.Scale(_waveAnnouncement,
            Vector2.one, new Vector2(0.85f, 0.85f), 0.4f, Ease.InExpo));
        yield return UIAnimator.Fade(_waveAnnouncement, 1f, 0f, 0.4f, Ease.InExpo);

        _announcementCoroutine = null;
    }

    private void OnStateChanged(GameState state)
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.style.display = state == GameState.Playing ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
