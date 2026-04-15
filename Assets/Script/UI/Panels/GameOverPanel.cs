using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class GameOverPanel : BasePanel
{
    public override string PanelId => "game-over";

    private Label _titleLabel;
    private Label _subtitleLabel;
    private Button _btnMainMenu;
    private VisualElement _overlay;
    private VisualElement _container;

    private bool _victory;

    [Header("VFX")]
    [SerializeField] private ParticleSystem victoryParticles;
    [SerializeField] private ParticleSystem defeatParticles;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _overlay      = root.Q<VisualElement>("overlay");
        _container    = root.Q<VisualElement>("container");
        _titleLabel   = root.Q<Label>("label-title");
        _subtitleLabel = root.Q<Label>("label-subtitle");
        _btnMainMenu  = root.Q<Button>("btn-main-menu");

<<<<<<< feature/ui-animation
        _btnMainMenu.clicked += OnMainMenu;
=======
        var btnMainMenu = root.Q<Button>("btn-main-menu");
        btnMainMenu.clicked += OnMainMenu;
        AudioManager.Instance.PauseAllAmbientSounds();
>>>>>>> main

        RegisterButtonAnimations(root);
    }

    public void Setup(bool victory)
    {
        _victory = victory;
    }

    protected override IEnumerator OnShow()
    {
<<<<<<< feature/ui-animation
        // Set Time.timeScale = 0 FIRST, before any yield.
        Time.timeScale = 0f;

        // Update text labels.
        if (_titleLabel != null)
            _titleLabel.text = _victory ? "VICTORY!" : "GAME OVER";
        if (_subtitleLabel != null)
            _subtitleLabel.text = _victory ? "You survived all rounds!" : "You have been defeated.";
=======
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.HandleFinishedGameSession();
        MenuMusic.Instance.StartMenuMusic();
        Time.timeScale = 1f;
    
        Hide();
>>>>>>> main

        if (_overlay == null || _container == null) yield break;

        // Initial state: everything invisible.
        _overlay.style.opacity   = 0f;
        _container.style.opacity = 0f;
        UIAnimator.SetScale(_container, new Vector2(0.35f, 0.35f));
        if (_titleLabel != null)   _titleLabel.style.opacity   = 0f;
        if (_subtitleLabel != null) _subtitleLabel.style.opacity = 0f;
        if (_btnMainMenu != null)  _btnMainMenu.style.opacity   = 0f;

        yield return null; // Let UI Toolkit apply state.

        // Phase 1: Fade overlay (Staging).
        StartCoroutine(UIAnimator.Fade(_overlay, 0f, 0.88f, 0.4f, Ease.OutQuad));
        yield return new WaitForSecondsRealtime(0.3f);

        // Play VFX particles.
        if (_victory)
            victoryParticles?.Play();
        else
            defeatParticles?.Play();

        // Scale pop and fade simultaneously.
        StartCoroutine(UIAnimator.Fade(_container, 0f, 1f, 0.4f, Ease.OutQuad));
        yield return UIAnimator.Scale(_container,
            new Vector2(0.35f, 0.35f), Vector2.one, 0.55f, Ease.OutElastic);

        // Phase 3: Title (Follow Through – element arrives after container).
        if (_titleLabel != null)
        {
            UIAnimator.SetTranslate(_titleLabel, new Vector2(0f, -15f));
            StartCoroutine(UIAnimator.FadeSlideIn(this, _titleLabel, new Vector2(0f, -15f), 0.35f, Ease.OutBack));
        }
        yield return new WaitForSecondsRealtime(0.18f);

        // Phase 4: Subtitle.
        if (_subtitleLabel != null)
            StartCoroutine(UIAnimator.Fade(_subtitleLabel, 0f, 1f, 0.3f, Ease.OutCubic));
        yield return new WaitForSecondsRealtime(0.22f);

        // Phase 5: Button (Staging – action appears last).
        if (_btnMainMenu != null)
        {
            yield return UIAnimator.Fade(_btnMainMenu, 0f, 1f, 0.3f, Ease.OutQuad);
            _btnMainMenu.Focus();
        }
    }

    protected override IEnumerator OnHide()
    {
        // Restore Time.timeScale BEFORE any yield.
        Time.timeScale = 1f;

        if (_overlay == null) yield break;

        var root = GetComponent<UIDocument>().rootVisualElement;
        yield return UIAnimator.Fade(root, 1f, 0f, 0.3f, Ease.InOutQuad);
    }

    private void OnMainMenu()
    {
        MenuMusic.Instance.PlayClick();
        GameSessionManager.Instance.SetState(GameState.None);

        Hide();

        var arenaScene = SceneManager.GetSceneByName("Arena");
        if (arenaScene.isLoaded)
            SceneManager.UnloadSceneAsync("Arena");
    }
}
