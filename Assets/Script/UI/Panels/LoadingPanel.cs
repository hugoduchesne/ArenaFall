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

    protected override void OnShow()
    {
        _playersReady = false;
        GameSessionManager.Instance.OnPlayersReady += () => _playersReady = true;
        StartCoroutine(LoadGameScene());
    }

    private IEnumerator LoadGameScene()
    {
        if (_labelStatus != null) _labelStatus.text = "Loading...";
        if (_progressBar != null) _progressBar.value = 0f;

        yield return null;
        yield return null;

        // Décharger Arena si déjà chargée (cas Restart)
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

        // Charger Arena en additif
        var load = SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Additive);
        load.allowSceneActivation = false;

        // Définir Arena comme scène active dès qu'elle est chargée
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
