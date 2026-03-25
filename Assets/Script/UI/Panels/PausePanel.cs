using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class PausePanel : BasePanel
{
    public override string PanelId => "pause";

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        root.Q<Button>("btn-resume").clicked += OnResume;
        root.Q<Button>("btn-settings").clicked += OnSettings;
        root.Q<Button>("btn-quit").clicked += OnQuitToMainMenu;
    }

    protected override void OnShow()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        // Attendre un frame pour que UI Toolkit soit prêt
        root.schedule.Execute(() =>
        {
            root.Q<Button>("btn-resume")?.Focus();
        }).StartingIn(50);
    }

    private void OnResume()
    {
        GameSessionManager.Instance.ResumeGame();
        UIManager.Instance.HidePanel("pause"); // ← au lieu de GoBack()
    }

    private void OnSettings()
    {
        UIManager.Instance.ShowPanel("settings");
    }

    private void OnQuitToMainMenu()
    {
        GameSessionManager.Instance.QuitToMainMenu();
        UIManager.Instance.HidePanel("pause");
        UIManager.Instance.ShowPanel("main-menu");
    }
}
