using UnityEngine;

public abstract class BasePanel : MonoBehaviour
{
    public abstract string PanelId { get; }

    protected virtual void Awake()
    {
        UIManager.Instance.RegisterPanel(PanelId, this);
        Hide();
    }

    public virtual void Show()
    {
        gameObject.SetActive(true);
        OnShow();
    }

    public virtual void Hide()
    {
        gameObject.SetActive(false);
        OnHide();
    }

    protected virtual void OnShow() {}
    protected virtual void OnHide() {}
}
