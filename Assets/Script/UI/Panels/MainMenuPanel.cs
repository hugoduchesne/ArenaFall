using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuPanel : BasePanel
{
    public override string PanelId => "main-menu";

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        root.Q<Button>("btn-play").clicked += () =>
        {
            UIManager.Instance.ShowPanel("game-config");
        };

        root.Q<Button>("btn-settings").clicked += () =>
            UIManager.Instance.ShowPanel("settings");

        root.Q<Button>("btn-exit").clicked += () =>
            Application.Quit();
    }

    protected override void OnShow()
    {
        Debug.Log("MainMenu affiché");
    }
}
