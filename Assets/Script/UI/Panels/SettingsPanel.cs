using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class SettingsPanel : BasePanel
{
    public override string PanelId => "settings";

    // Colonnes
    private VisualElement _columnCategories;
    private VisualElement _columnContent;
    private Label _infoTitle;
    private Label _infoDescription;

    // Catégories actives
    private Button _activeCategoryBtn;

    // Descriptions des actions
    private static readonly Dictionary<EAction, (string title, string description)> ActionInfo = new()
    {
        { EAction.Move,         ("Move",     "Déplace le personnage dans les 4 directions.") },
        { EAction.ComboAttack,  ("Attack",   "Déclenche une attaque au corps à corps.") },
        { EAction.FireBall,     ("FireBall", "Lance une boule de feu vers l'ennemi.") },
        { EAction.Pause,        ("Pause",    "Met le jeu en pause.") },
    };

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _columnCategories = root.Q("column-categories");
        _columnContent    = root.Q("column-content");
        _infoTitle        = root.Q<Label>("info-title");
        _infoDescription  = root.Q<Label>("info-description");

        // Footer
        root.Q<Button>("btn-back").clicked += () => UIManager.Instance.GoBack();

        // Charger le tab CONTROLS par défaut
        LoadControlsTab();
    }

    // ─── TABS ─────────────────────────────────────────────────────────

    private void LoadControlsTab()
    {
        _columnCategories.Clear();

        AddCategoryButton("Keybinds",      () => LoadKeybindsContent());
        AddCategoryButton("Axis Settings", () => LoadAxisSettingsContent());

        // Sélectionner Keybinds par défaut
        var firstBtn = _columnCategories.Q<Button>();
        SelectCategory(firstBtn);
        LoadKeybindsContent();
    }

    private void AddCategoryButton(string label, System.Action onClick)
    {
        var btn = new Button();
        btn.text = label;
        btn.AddToClassList("btn");
        btn.AddToClassList("btn-settings-category");

        btn.clicked += () =>
        {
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

        // Trouver les controllers par device
        PlayerInputController kbm = null, gamepad = null;
        foreach (var c in FindObjectsByType<PlayerInputController>(FindObjectsSortMode.None))
        {
            if (c.IsGamepad()) gamepad = c;
            else kbm = c;
        }

        AddKeybindsSection("Keyboard & Mouse", "keyboard_mouse", kbm, false);
        AddKeybindsSection("Gamepad",          "gamepad",        gamepad, true);
    }

    private void AddKeybindsSection(string title, string deviceId,
        PlayerInputController controller, bool isGamepad)
    {
        var header = new Label(title);
        header.AddToClassList("section-header");
        _columnContent.Add(header);

        // Keybinds filtrés par device
        var keybinds = isGamepad
            ? new List<(string label, EAction action, int bindingIndex)>
            {
                ("Attack",   EAction.ComboAttack, 0),
                ("FireBall", EAction.FireBall,    0),
                ("Pause",    EAction.Pause,       0),
            }
            : new List<(string label, EAction action, int bindingIndex)>
            {
                ("Move Up",    EAction.Move,        1),
                ("Move Down",  EAction.Move,        2),
                ("Move Left",  EAction.Move,        3),
                ("Move Right", EAction.Move,        4),
                ("Attack",     EAction.ComboAttack, 0),
                ("FireBall",   EAction.FireBall,    0),
                ("Pause",      EAction.Pause,       0),
            };

        foreach (var (label, action, bindingIndex) in keybinds)
            _columnContent.Add(CreateKeybindRow(label, deviceId, controller, action, bindingIndex));

        var resetBtn = new Button();
        resetBtn.text = $"Reset {title}";
        resetBtn.AddToClassList("btn-reset");
        resetBtn.clicked += () =>
        {
            InputManager.Instance.ResetProfile(deviceId);
            controller?.ResetBindings();
            LoadKeybindsContent();
        };
        _columnContent.Add(resetBtn);
    }

    private VisualElement CreateKeybindRow(string label, string playerId,
        PlayerInputController controller, EAction action, int bindingIndex)
    {
        var row = new VisualElement();
        row.AddToClassList("keybind-row");

        var lbl = new Label(label);
        lbl.AddToClassList("keybind-label");

        var btn = new Button();
        btn.AddToClassList("keybind-btn");
        btn.text = controller != null
            ? controller.GetBindingDisplayString(action, bindingIndex)
            : "N/A";

        // Hover → update info panel
        row.RegisterCallback<MouseEnterEvent>(_ =>
        {
            if (ActionInfo.TryGetValue(action, out var info))
                SetInfo(info.title, info.description);
        });

        // Clic → rebind
        btn.clicked += () =>
        {
            if (controller == null)
            {
                SetInfo("Aucun contrôleur", "Aucun contrôleur actif pour ce joueur.");
                return;
            }

            btn.text = "...";
            btn.AddToClassList("keybind-btn--rebinding");
            btn.SetEnabled(false);
            SetInfo("Rebind", "Appuyez sur une touche... (Échap pour annuler)");

            controller.StartRebind(action, bindingIndex, () =>
            {
                btn.text = controller.GetBindingDisplayString(action, bindingIndex);
                btn.RemoveFromClassList("keybind-btn--rebinding");
                btn.SetEnabled(true);

                var profile = InputManager.Instance.GetProfile(playerId);
                InputManager.Instance.SaveProfile(profile);

                if (ActionInfo.TryGetValue(action, out var info))
                    SetInfo(info.title, info.description);
            });
        };

        row.Add(lbl);
        row.Add(btn);
        return row;
    }

    // ─── AXIS SETTINGS ────────────────────────────────────────────────

    private void LoadAxisSettingsContent()
    {
        _columnContent.Clear();
        AddAxisSection("Keyboard & Mouse", "keyboard_mouse");
        AddAxisSection("Gamepad",          "gamepad");
    }

    private void AddAxisSection(string title, string playerId)
    {
        var header = new Label(title);
        header.AddToClassList("section-header");
        _columnContent.Add(header);

        var profile = InputManager.Instance.GetProfile(playerId);
        var s = profile.moveAxisSettings;

        _columnContent.Add(CreateSliderRow("Dead Zone", 0f, 0.5f, s.deadZone,
            val =>
            {
                var p = InputManager.Instance.GetProfile(playerId);
                var ax = p.moveAxisSettings;
                ax.deadZone = val;
                p.moveAxisSettings = ax;
                InputManager.Instance.SaveProfile(p);
            },
            "Dead Zone", "Zone morte du stick — ignore les petits mouvements involontaires."));

        _columnContent.Add(CreateToggleRow("Inverser X", s.invertX,
            val =>
            {
                var p = InputManager.Instance.GetProfile(playerId);
                var ax = p.moveAxisSettings;
                ax.invertX = val;
                p.moveAxisSettings = ax;
                InputManager.Instance.SaveProfile(p);
            },
            "Inverser X", "Inverse le mouvement horizontal."));

        _columnContent.Add(CreateToggleRow("Inverser Y", s.invertY,
            val =>
            {
                var p = InputManager.Instance.GetProfile(playerId);
                var ax = p.moveAxisSettings;
                ax.invertY = val;
                p.moveAxisSettings = ax;
                InputManager.Instance.SaveProfile(p);
            },
            "Inverser Y", "Inverse le mouvement vertical."));
    }

    private VisualElement CreateSliderRow(string label, float min, float max,
        float initialValue, System.Action<float> onChange,
        string infoTitle, string infoDesc)
    {
        var row = new VisualElement();
        row.AddToClassList("axis-row");

        var lbl = new Label(label);
        lbl.AddToClassList("axis-label");

        var slider = new Slider(min, max);
        slider.value = initialValue;
        slider.RegisterValueChangedCallback(evt => onChange(evt.newValue));

        row.RegisterCallback<MouseEnterEvent>(_ => SetInfo(infoTitle, infoDesc));

        row.Add(lbl);
        row.Add(slider);
        return row;
    }

    private VisualElement CreateToggleRow(string label, bool initialValue,
        System.Action<bool> onChange, string infoTitle, string infoDesc)
    {
        var row = new VisualElement();
        row.AddToClassList("axis-row");

        var lbl = new Label(label);
        lbl.AddToClassList("axis-label");

        var toggle = new Toggle();
        toggle.value = initialValue;
        toggle.RegisterValueChangedCallback(evt => onChange(evt.newValue));

        row.RegisterCallback<MouseEnterEvent>(_ => SetInfo(infoTitle, infoDesc));

        row.Add(lbl);
        row.Add(toggle);
        return row;
    }

    // ─── INFO PANEL ───────────────────────────────────────────────────

    private void SetInfo(string title, string description)
    {
        if (_infoTitle == null || _infoDescription == null)
        {
            Debug.LogWarning("info-title ou info-description introuvable dans le UXML !");
            return;
        }
        _infoTitle.text = title.ToUpper();
        _infoDescription.text = description;
    }
}
