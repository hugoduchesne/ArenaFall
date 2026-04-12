using UnityEngine;
using UnityEngine.UIElements;

public class HomePanel : BasePanel
{
    public override string PanelId => "home";

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        var btn = root.Q<Button>("btn-start");

        if (btn == null)
        {
            Debug.LogWarning("btn-start introuvable !");
            return;
        }

        btn.clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            UIManager.Instance.ShowPanel("main-menu");
        };
    }

    protected override void OnShow()
    {
        Debug.Log("Home affiché");
    }
}
