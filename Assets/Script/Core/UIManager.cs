using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    private Dictionary<string, BasePanel> _panels = new();
    private Stack<BasePanel> _navigationStack = new();

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void Start()
    {
        ShowPanel("home");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive)
        {
            Debug.Log($"[UIManager] Scène additive chargée : {scene.name}");
            return;
        }

        _navigationStack.Clear();

        Debug.Log($"[UIManager] Scène chargée : {scene.name}");
    }

    private void OnSceneUnloaded(Scene scene)
    {
        var keysToRemove = new List<string>();
        foreach (var kvp in _panels)
        {
            if (kvp.Value == null)
                keysToRemove.Add(kvp.Key);
        }
        foreach (var key in keysToRemove)
            _panels.Remove(key);

        _navigationStack.Clear();

        if (scene.name == "Arena")
        {
            if (GameSessionManager.Instance.State == GameState.Paused)
                ShowPanel("main-menu");
            else if (GameSessionManager.Instance.State == GameState.None
                    && !GameSessionManager.Instance.IsRestarting)
                ShowPanel("home");
        }

        Debug.Log($"[UIManager] Scène déchargée : {scene.name}");
    }

    public void RegisterPanel(string id, BasePanel panel)
    {
        _panels[id] = panel;
        Debug.Log($"Panel enregistré : {id}");
    }

    public void ShowPanel(string id)
    {
        if (!_panels.ContainsKey(id))
        {
            Debug.LogWarning($"Panel introuvable : {id}");
            return;
        }

        if (_navigationStack.TryPeek(out var current))
            current.Hide();

        var next = _panels[id];
        _navigationStack.Push(next);
        next.Show();
    }

    public void HidePanel(string id)
    {
        if (!_panels.ContainsKey(id)) return;
        _panels[id].Hide();
    }

    public void GoBack()
    {
        if (_navigationStack.Count <= 1) return;
        _navigationStack.Pop().Hide();
        _navigationStack.Peek().Show();
    }

    public void GoToRoot(string rootId)
    {
        while (_navigationStack.Count > 0)
            _navigationStack.Pop().Hide();
        ShowPanel(rootId);
    }

    public BasePanel GetPanel(string id)
    {
        return _panels.TryGetValue(id, out var panel) ? panel : null;
    }
}
