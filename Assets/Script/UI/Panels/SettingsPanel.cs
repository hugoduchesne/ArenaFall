using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class SettingsPanel : BasePanel
{
    public override string PanelId => "settings";

    private VisualElement _root;
    private VisualElement _columnCategories;
    private VisualElement _columnContent;
    private ScrollView _scrollViewContent;
    private Label _infoTitle;
    private Label _infoDescription;

    private Button _activeCategoryBtn;
    private Button _activeTabBtn;

    private static readonly Dictionary<EAction, (string title, string description)> ActionInfo = new()
    {
        { EAction.Move,        ("Move",     "Move the character in 4 directions.") },
        { EAction.ComboAttack, ("Attack",   "Triggers a melee attack.") },
        { EAction.FireBall,    ("FireBall", "Launches a fireball at the enemy.") },
        { EAction.Pause,       ("Pause",    "Pauses the game.") },
    };

    private void Update()
    {
        // Bouton B gamepad = retour
        if (UnityEngine.InputSystem.Gamepad.current != null &&
            UnityEngine.InputSystem.Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            UIManager.Instance.GoBack();
        }
    }

    private void OnEnable()
    {
        MenuMusic.Instance.PlayClick();
        var documentRoot = GetComponent<UIDocument>().rootVisualElement;
        _root = documentRoot.Q<VisualElement>("root") ?? documentRoot;

        _columnCategories = _root.Q("column-categories");
        _columnContent    = _root.Q("column-content");
        _scrollViewContent = _root.Q<ScrollView>("column-content");
        _infoTitle        = _root.Q<Label>("info-title");
        _infoDescription  = _root.Q<Label>("info-description");

        // Footer
        _root.Q<Button>("btn-back").clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            UIManager.Instance.GoBack();
        };

        SetupTabs();
        // Register button animations for categories and footer only.
        RegisterButtonAnimations(_root.Q("column-categories"));
        RegisterButtonAnimations(_root.Q("footer"));
        RegisterButtonAnimations(_root);
    }

    protected override IEnumerator OnShow()
    {
        if (_root == null) yield break;

        _root.style.opacity = 0f;
        UIAnimator.SetTranslate(_root, new Vector2(-100f, 0f));

        yield return null;
        yield return UIAnimator.FadeSlideIn(this, _root, new Vector2(-100f, 0f), 0.35f, Ease.OutCubic);
    }

    protected override IEnumerator OnHide()
    {
        if (_root == null) yield break;
        yield return UIAnimator.FadeSlideOut(this, _root, new Vector2(-80f, 0f), 0.22f, Ease.InCubic);
    }

    // ─── TAB HEADER ───────────────────────────────────────────────────

    private void SetupTabs()
    {
        var tabControls = _root.Q<Button>("btn-tab-main-controls");
        var tabSound    = _root.Q<Button>("btn-tab-sound");

        SelectTab(tabControls);
        LoadControlsTab();

        if (tabControls != null)
            tabControls.clicked += () => { MenuMusic.Instance.PlayClick(); SelectTab(tabControls); LoadControlsTab(); };
        if (tabSound != null)
            tabSound.clicked += () => { MenuMusic.Instance.PlayClick(); SelectTab(tabSound); LoadSoundTab(); };
    }

    private void SelectTab(Button tab)
    {
        if (_activeTabBtn != null)
            _activeTabBtn.RemoveFromClassList("btn--active");
        _activeTabBtn = tab;
        if (_activeTabBtn != null)
            _activeTabBtn.AddToClassList("btn--active");
    }

    // ─── TABS ─────────────────────────────────────────────────────────

    private void LoadControlsTab()
    {
        _columnCategories.Clear();

        AddCategoryButton("Keybinds",      () => LoadKeybindsContent());
        AddCategoryButton("Axis Settings", () => LoadAxisSettingsContent());

        // Select Keybinds by default
        var firstBtn = _columnCategories.Q<Button>();
        SelectCategory(firstBtn);
        LoadKeybindsContent();
    }

    private void AddCategoryButton(string label, System.Action onClick)
    {
        var btn = new Button
        {
            text = label
        };
        btn.AddToClassList("btn");
        btn.AddToClassList("btn-settings-category");

        btn.clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            SelectCategory(btn);
            onClick?.Invoke();
        };

        // Hover → update info panel
        btn.RegisterCallback<MouseEnterEvent>(_ =>
        {
            SetInfo(label, "");
        });

        _columnCategories.Add(btn);
    }

    private void SelectCategory(Button selected)
    {
        foreach (var btn in _columnCategories.Query<Button>().ToList())
            btn.RemoveFromClassList("btn--active");

        selected.AddToClassList("btn--active");
        _activeCategoryBtn = selected;
    }

    // ─── KEYBINDS ─────────────────────────────────────────────────────

    private void LoadKeybindsContent()
    {
        _columnContent.Clear();
        AddKeybindsSection("Keyboard & Mouse", "keyboard_mouse", false);
        AddKeybindsSection("Gamepad",          "gamepad",        true);
        RegisterButtonAnimations(_columnContent);

        // Focus la première row pour que le scroll fonctionne
        _columnContent.schedule.Execute(() =>
        {
            if (_scrollViewContent != null)
            {
                _scrollViewContent.RegisterCallback<NavigationMoveEvent>(evt =>
                {
                    if (evt.direction == NavigationMoveEvent.Direction.Up)
                        _scrollViewContent.scrollOffset -= new Vector2(0, 50);
                    else if (evt.direction == NavigationMoveEvent.Direction.Down)
                        _scrollViewContent.scrollOffset += new Vector2(0, 50);
                });
            }
        }).StartingIn(50);
    }

    private void AddKeybindsSection(string title, string deviceId, bool isGamepad)
    {
        var header = new Label(title);
        header.AddToClassList("section-header");
        _columnContent.Add(header);

        var keybinds = isGamepad
            ? new List<(string label, EAction action, int bindingIndex)>
            {
                ("Attack",   EAction.ComboAttack, 0),  // index 0 in the Gamepad group
                ("FireBall", EAction.FireBall,    0),
                ("Pause",    EAction.Pause,       0),
            }
            : new List<(string label, EAction action, int bindingIndex)>
            {
                ("Move Up",    EAction.Move,        0),  // index 0 in the Keyboard&Mouse group
                ("Move Down",  EAction.Move,        1),
                ("Move Left",  EAction.Move,        2),
                ("Move Right", EAction.Move,        3),
                ("Attack",     EAction.ComboAttack, 0),
                ("FireBall",   EAction.FireBall,    0),
                ("Pause",      EAction.Pause,       0),
            };

        foreach (var (label, action, bindingIndex) in keybinds)
            _columnContent.Add(CreateKeybindRow(label, deviceId, action, bindingIndex));

        var resetBtn = new Button();
        resetBtn.text = $"Reset {title}";
        resetBtn.AddToClassList("btn-reset");
        resetBtn.clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            InputManager.Instance.ResetProfile(deviceId);
            LoadKeybindsContent();
        };
        _columnContent.Add(resetBtn);
    }

    private VisualElement CreateKeybindRow(string label, string deviceId,
        EAction action, int bindingIndex)
    {
        var row = new VisualElement();
        row.AddToClassList("keybind-row");
        row.focusable = true;
        row.tabIndex = 0;

        var lbl = new Label(label);
        lbl.AddToClassList("keybind-label");

        var btn = new Button();
        btn.AddToClassList("keybind-btn");
        btn.focusable = false;
        btn.tabIndex = -1;

        // Show current binding
        btn.text = InputManager.Instance.GetBindingDisplayString(deviceId, action, bindingIndex);

        row.RegisterCallback<MouseEnterEvent>(_ =>
        {
            if (ActionInfo.TryGetValue(action, out var info))
                SetInfo(info.title, info.description);
        });

        row.RegisterCallback<NavigationSubmitEvent>(_ => StartRebindForRow(deviceId, action, bindingIndex, btn));

        btn.clicked += () =>
        {
            MenuMusic.Instance.PlayClick();
            bool requestingGamepad = deviceId == "gamepad";
            bool activeIsGamepad = UnityEngine.InputSystem.Gamepad.current != null &&
                                UnityEngine.InputSystem.Gamepad.current.wasUpdatedThisFrame;

            if (requestingGamepad != activeIsGamepad)
            {
                SetError("Wrong device",
                    requestingGamepad
                        ? "Connect a gamepad to rebind gamepad controls."
                        : "Use keyboard & mouse to rebind these controls.");
                return;
            }

            StartRebindForRow(deviceId, action, bindingIndex, btn);
        };

        row.Add(lbl);
        row.Add(btn);
        return row;
    }

    private void StartRebindForRow(string deviceId, EAction action, int bindingIndex, Button btn)
    {
        btn.text = "...";
        btn.AddToClassList("keybind-btn--rebinding");
        btn.SetEnabled(false);
        SetInfo("Rebind", "Press a key... (Escape to cancel)");

        InputManager.Instance.StartRebind(deviceId, action, bindingIndex,
            onComplete: () =>
            {
                btn.text = InputManager.Instance
                    .GetBindingDisplayString(deviceId, action, bindingIndex);
                btn.RemoveFromClassList("keybind-btn--rebinding");
                btn.SetEnabled(true);

                if (ActionInfo.TryGetValue(action, out var info))
                    SetInfo(info.title, info.description);
            },
            onCancel: () =>
            {
                btn.text = InputManager.Instance
                    .GetBindingDisplayString(deviceId, action, bindingIndex);
                btn.RemoveFromClassList("keybind-btn--rebinding");
                btn.SetEnabled(true);
                SetInfo("Cancelled", "The rebind was cancelled.");
            });
    }

    // ─── AXIS SETTINGS ────────────────────────────────────────────────

    private void LoadAxisSettingsContent()
    {
        _columnContent.Clear();
        AddAxisSection("Keyboard & Mouse", "keyboard_mouse");
        AddAxisSection("Gamepad",          "gamepad");
        RegisterButtonAnimations(_columnContent);
    }

    private void AddAxisSection(string title, string playerId)
    {
        var header = new Label(title);
        header.AddToClassList("section-header");
        _columnContent.Add(header);

        var profile = InputManager.Instance.GetProfile(playerId);
        var s = profile.moveAxisSettings;

        // Dead zone seulement pour le gamepad
        if (playerId == "gamepad")
        {
            _columnContent.Add(CreateSliderRow("Dead Zone", 0f, 0.5f, s.deadZone,
                val =>
                {
                    var p = InputManager.Instance.GetProfile(playerId);
                    var ax = p.moveAxisSettings;
                    ax.deadZone = val;
                    p.moveAxisSettings = ax;
                    InputManager.Instance.SaveProfile(p);
                },
                "Dead Zone", "Dead zone of the stick — ignores small unintentional movements."));
        }

        _columnContent.Add(CreateToggleRow("Inverser X", s.invertX,
            val =>
            {
                var p = InputManager.Instance.GetProfile(playerId);
                var ax = p.moveAxisSettings;
                ax.invertX = val;
                p.moveAxisSettings = ax;
                InputManager.Instance.SaveProfile(p);
            },
            "Inverser X", "Inverts horizontal movement."));

        _columnContent.Add(CreateToggleRow("Inverser Y", s.invertY,
            val =>
            {
                var p = InputManager.Instance.GetProfile(playerId);
                var ax = p.moveAxisSettings;
                ax.invertY = val;
                p.moveAxisSettings = ax;
                InputManager.Instance.SaveProfile(p);
            },
            "Inverser Y", "Inverts vertical movement."));
    }

    private VisualElement CreateSliderRow(string label, float min, float max,
        float initialValue, System.Action<float> onChange,
        string infoTitle, string infoDesc)
    {
        var row = new VisualElement();
        row.AddToClassList("axis-row");
        row.focusable = true;
        row.tabIndex = 0;

        var lbl = new Label(label);
        lbl.AddToClassList("axis-label");

        var slider = new Slider(min, max);
        slider.value = initialValue;
        slider.focusable = false;
        slider.tabIndex = -1;
        slider.RegisterValueChangedCallback(evt => onChange(evt.newValue));

        row.RegisterCallback<PointerEnterEvent>(_ => {
            row.AddToClassList("axis-row--hover");
            SetInfo(infoTitle, infoDesc);
        });
        row.RegisterCallback<PointerLeaveEvent>(_ => {
            row.RemoveFromClassList("axis-row--hover");
        });
        row.RegisterCallback<FocusEvent>(_ => SetInfo(infoTitle, infoDesc));

        row.Add(lbl);
        row.Add(slider);
        return row;
    }

    private VisualElement CreateToggleRow(string label, bool initialValue,
        System.Action<bool> onChange, string infoTitle, string infoDesc)
    {
        var row = new VisualElement();
        row.AddToClassList("axis-row");
        row.focusable = true;
        row.tabIndex = 0;

        var lbl = new Label(label);
        lbl.AddToClassList("axis-label");

        var toggle = new Toggle();
        toggle.value = initialValue;
        toggle.focusable = false;
        toggle.tabIndex = -1;
        toggle.RegisterValueChangedCallback(evt => onChange(evt.newValue));

        row.RegisterCallback<PointerEnterEvent>(_ => {
            row.AddToClassList("axis-row--hover");
            SetInfo(infoTitle, infoDesc);
        });
        row.RegisterCallback<PointerLeaveEvent>(_ => {
            row.RemoveFromClassList("axis-row--hover");
        });
        row.RegisterCallback<FocusEvent>(_ => SetInfo(infoTitle, infoDesc));

        row.Add(lbl);
        row.Add(toggle);
        return row;
    }

    // ─── SOUND ────────────────────────────────────────────────────────

    private void LoadSoundTab()
    {
        _columnCategories.Clear();
        AddCategoryButton("Music",    LoadMusicContent);
        AddCategoryButton("SFX",      LoadSFXContent);

        var firstBtn = _columnCategories.Q<Button>();
        SelectCategory(firstBtn);
        LoadMusicContent();
    }

    private void LoadMusicContent()
    {
        _columnContent.Clear();

        _columnContent.Add(MakeSectionHeader("Gameplay"));
        _columnContent.Add(CreateSoundSlider("Music",        GameLoopSoundSetting.KeyMusic,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetMusicVolume(v),
            "Gameplay Music",   "Volume of the background music during gameplay rounds."));
        _columnContent.Add(CreateSoundSlider("Jingles",      GameLoopSoundSetting.KeyJingles,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetJingleVolume(v),
            "Jingles",          "Volume of round start and victory/defeat fanfares."));
        _columnContent.Add(CreateSoundSlider("Ambient Wind", GameLoopSoundSetting.KeyAmbientWind,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetAmbientWindSoundVolume(v),
            "Ambient Wind",     "Volume of ambient wind sounds in the arena."));
        _columnContent.Add(CreateSoundSlider("Ambient Lava", GameLoopSoundSetting.KeyAmbientLava,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetAmbientLavaSoundVolume(v),
            "Ambient Lava",     "Volume of ambient lava sounds in the arena."));

        _columnContent.Add(MakeSectionHeader("Menu"));
        _columnContent.Add(CreateSoundSlider("Menu Music", MenuMusicSetting.KeyMusic,
            v => {
                var s = MenuMusic.Instance?.GetComponent<MenuMusicSetting>();
                if (s != null) { s.setMusicVolume(v); MenuMusic.Instance.ApplyMusicVolume(); }
            },
            "Menu Music",       "Volume of the main menu background music."));
        _columnContent.Add(CreateSoundSlider("Menu Click",  MenuMusicSetting.KeyClick,
            v => MenuMusic.Instance?.GetComponent<MenuMusicSetting>()?.setClickVolume(v),
            "Menu Click",       "Volume of button click sound effects in menus."));

        RegisterButtonAnimations(_columnContent);
    }

    private void LoadSFXContent()
    {
        _columnContent.Clear();

        _columnContent.Add(MakeSectionHeader("Combat"));
        _columnContent.Add(CreateSoundSlider("Sword Attack",    GameLoopSoundSetting.KeySwordAttack,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetSwordAttackVolume(v),
            "Sword Attack",     "Volume of the player's melee sword attacks."));
        _columnContent.Add(CreateSoundSlider("Enemy Attack",    GameLoopSoundSetting.KeyEnemyAttack,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetEnemyAttackVolume(v),
            "Enemy Attack",     "Volume of enemy attack sounds."));
        _columnContent.Add(CreateSoundSlider("FireBall Launch", GameLoopSoundSetting.KeyFireBallStart,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetFireBallStartVolume(v),
            "FireBall Launch",  "Volume of the fireball charge and launch sound."));
        _columnContent.Add(CreateSoundSlider("FireBall Impact", GameLoopSoundSetting.KeyFireBallImpact,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetFireBallImpactVolume(v),
            "FireBall Impact",  "Volume of the fireball explosion on impact."));

        _columnContent.Add(MakeSectionHeader("Movement"));
        _columnContent.Add(CreateSoundSlider("Player Running",  GameLoopSoundSetting.KeyPlayerRunning,
            v => FindAnyObjectByType<GameLoopSoundSetting>()?.SetPlayerRunningVolume(v),
            "Player Running",   "Volume of the player's footstep sounds."));

        RegisterButtonAnimations(_columnContent);
    }

    private VisualElement CreateSoundSlider(string label, string prefsKey,
        System.Action<int> applyLive, string infoTitle, string infoDesc)
    {
        int initial = PlayerPrefs.GetInt(prefsKey, 100);
        return CreateSliderRow(label, 0, 100, initial,
            val => {
                int intVal = Mathf.RoundToInt(val);
                PlayerPrefs.SetInt(prefsKey, intVal);
                PlayerPrefs.Save();
                applyLive?.Invoke(intVal);
            },
            infoTitle, infoDesc);
    }

    private static Label MakeSectionHeader(string text)
    {
        var header = new Label(text);
        header.AddToClassList("section-header");
        return header;
    }

    // ─── INFO PANEL ───────────────────────────────────────────────────

    private void SetError(string title, string description)
    {
        if (_infoTitle == null || _infoDescription == null) return;

        _infoTitle.text = title.ToUpper();
        _infoTitle.AddToClassList("info-title--error");

        _infoDescription.text = description;
        _infoDescription.AddToClassList("info-description--error");
    }

    private void SetInfo(string title, string description)
    {
        if (_infoTitle == null || _infoDescription == null)
        {
            Debug.LogWarning("info-title or info-description not found in UXML!");
            return;
        }

        // Retirer les classes d'erreur si présentes
        _infoTitle.RemoveFromClassList("info-title--error");
        _infoDescription.RemoveFromClassList("info-description--error");

        _infoTitle.text = title.ToUpper();
        _infoDescription.text = description;
    }
}
