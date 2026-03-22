using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class LoadingPanel : BasePanel
{
    public override string PanelId => "loading";

    private ProgressBar _progressBar;
    private Label _labelStatus;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        _progressBar = root.Q<ProgressBar>("progress-bar");
        _labelStatus = root.Q<Label>("label-status");
    }

    protected override void OnShow()
    {
        StartCoroutine(LoadGameScene());
    }

    private IEnumerator LoadGameScene()
    {
        if (_labelStatus != null) _labelStatus.text = "Loading...";
        if (_progressBar != null) _progressBar.value = 0f;

        var operation = SceneManager.LoadSceneAsync("Arena");
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            if (_progressBar != null)
                _progressBar.value = operation.progress * 100f;
            yield return null;
        }

        if (_progressBar != null) _progressBar.value = 100f;
        if (_labelStatus != null) _labelStatus.text = "Ready!";

        yield return new WaitForSeconds(0.5f);

        operation.allowSceneActivation = true;
    }
}
