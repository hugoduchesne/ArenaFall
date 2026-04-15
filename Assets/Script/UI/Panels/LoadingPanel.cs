using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class LoadingPanel : BasePanel
{
    public override string PanelId => "loading";

    private ProgressBar _progressBar;
    private Label _labelStatus;
    private bool _playersReady = false;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        _progressBar = root.Q<ProgressBar>("progress-bar");
        _labelStatus = root.Q<Label>("label-status");
    }

    protected override IEnumerator OnShow()
    {
        _playersReady = false;
        GameSessionManager.Instance.OnPlayersReady += () => _playersReady = true;

        // Fade in panel quickly.
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.style.opacity = 0f;
        yield return null;
        StartCoroutine(UIAnimator.Fade(root, 0f, 1f, 0.3f, Ease.OutQuad));

        StartCoroutine(LoadGameScene());
    }

    protected override IEnumerator OnHide()
    {
        // Fade out before deactivation.
        var root = GetComponent<UIDocument>().rootVisualElement;
        yield return UIAnimator.Fade(root, 1f, 0f, 0.35f, Ease.InOutQuad);
    }

    private IEnumerator LoadGameScene()
    {
        if (_labelStatus != null) _labelStatus.text = "Loading...";
        if (_progressBar != null) _progressBar.value = 0f;

        yield return null;
        yield return null;

        // Unload Arena if already loaded (Restart case).
        var arenaScene = SceneManager.GetSceneByName("Arena");
        if (arenaScene.isLoaded)
        {
            var unload = SceneManager.UnloadSceneAsync("Arena");
            while (!unload.isDone)
            {
                if (_progressBar != null)
                    _progressBar.value = unload.progress * 50f;
                yield return null;
            }
        }

        // Load Arena additively.
        var load = SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Additive);
        load.allowSceneActivation = false;

        load.completed += _ =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Arena"));
            Debug.Log($"[Loading] Scène active : {SceneManager.GetActiveScene().name}");
        };

        while (load.progress < 0.9f)
        {
            if (_progressBar != null)
                _progressBar.value = 50f + load.progress * 50f;
            yield return null;
        }

        if (_progressBar != null) _progressBar.value = 100f;
        if (_labelStatus != null) _labelStatus.text = "Ready!";

        yield return new WaitForSeconds(0.5f);

        load.allowSceneActivation = true;

        yield return new WaitUntil(() => _playersReady);
        Debug.Log($"[Loading] Joueurs prêts !");
        
        MenuMusic.Instance.StopMenuMusic();
        yield return new WaitForSeconds(0.2f);
        GameSessionManager.Instance.SetRestarting(false);
        Hide();
    }
}
