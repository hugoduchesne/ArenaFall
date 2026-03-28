using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class WaveHUDPanel : MonoBehaviour
{
    private ProgressBar _progressBar;
    private Label _waveAnnouncement;

    private void Awake()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        _progressBar      = root.Q<ProgressBar>("wave-progress");
        _waveAnnouncement = root.Q<Label>("wave-announcement");

        if (_waveAnnouncement != null)
            _waveAnnouncement.style.opacity = 0f;
    }

    private void OnEnable()
    {
        // S'abonner le plus tôt possible
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        yield return new WaitUntil(() => GameLoop.Instance != null);

        GameLoop.Instance.OnWaveChanged -= OnWaveChanged;
        GameLoop.Instance.OnWaveChanged += OnWaveChanged;

        GameSessionManager.Instance.OnStateChanged -= OnStateChanged;
        GameSessionManager.Instance.OnStateChanged += OnStateChanged;
    }

    private void Start()
    {
        GameLoop.Instance.OnWaveChanged += OnWaveChanged;
        GameSessionManager.Instance.OnStateChanged += OnStateChanged;
    }

    private void OnDestroy()
    {
        if (GameLoop.Instance != null)
            GameLoop.Instance.OnWaveChanged -= OnWaveChanged;
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnStateChanged -= OnStateChanged;
    }

    private void OnWaveChanged(int current, int total)
    {
        // Progress bar
        if (_progressBar != null)
        {
            _progressBar.highValue = total;
            _progressBar.value     = current;
        }

        // Annonce
        StartCoroutine(ShowWaveAnnouncement(current));
    }

    private IEnumerator ShowWaveAnnouncement(int wave)
    {
        if (_waveAnnouncement == null) yield break;

        _waveAnnouncement.text = $"WAVE {wave}";

        // Fade in
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime * 2f;
            _waveAnnouncement.style.opacity = Mathf.Clamp01(t);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(1.5f);

        // Fade out
        t = 1f;
        while (t > 0f)
        {
            t -= Time.unscaledDeltaTime * 2f;
            _waveAnnouncement.style.opacity = Mathf.Clamp01(t);
            yield return null;
        }
    }

    private void OnStateChanged(GameState state)
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.style.display = state == GameState.Playing
            ? DisplayStyle.Flex
            : DisplayStyle.None;
    }
}
