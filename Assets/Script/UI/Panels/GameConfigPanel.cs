using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class GameConfigPanel : BasePanel
{
    public override string PanelId => "game-config";

    private GameSessionConfig _config;
    private int _currentStep = 0;
    private int TotalSteps => _config == null ? 4 : 3 + Mathf.Max(1, _config.playerCount);

    // ── Step UI ───────────────────────────────────────────────────────────
    private VisualElement _stepPlayers;
    private VisualElement _stepControllers;
    private VisualElement _stepDifficulty;
    private VisualElement _stepAvatarP1;
    private VisualElement _stepAvatarP2;

    // Step indicators
    private Label _stepIndicator0;
    private Label _stepIndicator1;
    private Label _stepIndicator2;
    private Label _stepIndicator3;
    private Label _stepIndicator4;
    private Label _headerTitle;

    // Controllers step
    private Label _player1DeviceLabel;
    private Label _player2DeviceLabel;
    private VisualElement _player2Section;

    // Footer
    private Button _btnBack;
    private Button _btnNext;

    // Container principal
    private VisualElement _container;

    // ── Avatar state ──────────────────────────────────────────────────────
    private AvatarData[] _allAvatars;
    private readonly AvatarData[] _selectedAvatar  = new AvatarData[2];
    private readonly int[]        _layerMask        = new int[2];
    private readonly int[][]      _colorIndices     = new int[2][];
    private readonly float[]      _scale            = { 1f, 1f };

    // Avatar step UI refs
    private readonly ScrollView[]    _avatarGrids      = new ScrollView[2];
    private readonly VisualElement[] _layerToggleEls   = new VisualElement[2];
    private readonly ScrollView[]    _colorRegionEls   = new ScrollView[2];
    private readonly Label[]         _avatarNameLabels = new Label[2];
    private readonly Slider[]        _scaleSliders     = new Slider[2];

    // Gamepad navigation
    private float _inputCooldown = 0f;
    private const float InputCooldownDuration = 0.2f;
    private bool _isStepTransitioning;

    private void Update()
    {
        if (_inputCooldown > 0f)
        {
            _inputCooldown -= Time.unscaledDeltaTime;
            return;
        }

        var gamepad = UnityEngine.InputSystem.Gamepad.current;
        if (gamepad == null) return;

        var focusedElement = GetComponent<UIDocument>()
            .rootVisualElement.focusController?.focusedElement;

        bool isOnFooter = focusedElement == _btnNext || focusedElement == _btnBack;

        if (gamepad.leftStick.down.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame)
        {
            if (!isOnFooter)
            {
                _btnNext.Focus();
                _inputCooldown = InputCooldownDuration;
            }
        }
        else if (gamepad.leftStick.up.wasPressedThisFrame || gamepad.dpad.up.wasPressedThisFrame)
        {
            if (!isOnFooter)
            {
                _btnBack.Focus();
                _inputCooldown = InputCooldownDuration;
            }
            else
            {
                FocusCurrentStep();
                _inputCooldown = InputCooldownDuration;
            }
        }
        else if (gamepad.leftStick.left.wasPressedThisFrame || gamepad.dpad.left.wasPressedThisFrame)
        {
            if (isOnFooter)
            {
                _btnBack.Focus();
                _inputCooldown = InputCooldownDuration;
            }
        }
        else if (gamepad.leftStick.right.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame)
        {
            if (isOnFooter)
            {
                _btnNext.Focus();
                _inputCooldown = InputCooldownDuration;
            }
        }
        else if (gamepad.buttonSouth.wasPressedThisFrame)
        {
            var focused = focusedElement as Button;
            if (focused == _btnNext)
            {
                OnNext();
                _inputCooldown = InputCooldownDuration;
            }
            else if (focused == _btnBack)
            {
                OnBack();
                _inputCooldown = InputCooldownDuration;
            }
            else if (focused != null)
            {
                focused.SendEvent(NavigationSubmitEvent.GetPooled());
                _inputCooldown = InputCooldownDuration;
            }
        }
    }

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _config = new GameSessionConfig();
        _currentStep = 0;

        // Core step elements
        _container       = root.Q<VisualElement>("container");
        _stepPlayers     = root.Q("step-players");
        _stepControllers = root.Q("step-controllers");
        _stepDifficulty  = root.Q("step-difficulty");
        _stepAvatarP1    = root.Q("step-avatar-p1");
        _stepAvatarP2    = root.Q("step-avatar-p2");

        // Step indicators
        _stepIndicator0 = root.Q<Label>("step-0");
        _stepIndicator1 = root.Q<Label>("step-1");
        _stepIndicator2 = root.Q<Label>("step-2");
        _stepIndicator3 = root.Q<Label>("step-3");
        _stepIndicator4 = root.Q<Label>("step-4");
        _headerTitle    = root.Q<Label>("config-header-title");

        // Controllers step
        _player1DeviceLabel = root.Q<Label>("label-player1-device");
        _player2DeviceLabel = root.Q<Label>("label-player2-device");
        _player2Section     = root.Q("player2-section");

        // Footer
        _btnBack = root.Q<Button>("btn-back");
        _btnNext = root.Q<Button>("btn-next");

        // Avatar step UI refs
        string[] suffixes = { "p1", "p2" };
        for (int p = 0; p < 2; p++)
        {
            string s = suffixes[p];
            _avatarGrids[p]      = root.Q<ScrollView>($"avatar-grid-{s}");
            _layerToggleEls[p]   = root.Q<VisualElement>($"layer-toggles-{s}");
            _colorRegionEls[p]   = root.Q<ScrollView>($"color-regions-{s}");
            _avatarNameLabels[p] = root.Q<Label>($"avatar-name-{s}");
            _scaleSliders[p]     = root.Q<Slider>($"slider-scale-{s}");
        }

        // Avatar data
        _allAvatars = Resources.LoadAll<AvatarData>("Avatars");
        LoadSavedAvatarSelections();
        BuildAvatarGrids();

        // Scale slider callbacks
        for (int p = 0; p < 2; p++)
        {
            int playerIdx = p;
            if (_scaleSliders[p] != null)
                _scaleSliders[p].RegisterValueChangedCallback(evt => _scale[playerIdx] = evt.newValue);
        }

        // Button bindings
        root.Q<Button>("btn-1-player").clicked  += () => SetPlayerCount(1);
        root.Q<Button>("btn-2-players").clicked += () => SetPlayerCount(2);
        root.Q<Button>("btn-swap").clicked      += SwapControllers;

        _btnBack.RegisterCallback<ClickEvent>(evt =>
        {
            MenuMusic.Instance.PlayClick();
            if (evt.pointerId == PointerId.mousePointerId) OnBack();
        });

        _btnNext.RegisterCallback<ClickEvent>(evt =>
        {
            MenuMusic.Instance.PlayClick();
            if (evt.pointerId == PointerId.mousePointerId) OnNext();
        });

        RefreshStep();
        RefreshDeviceLabels();
        BuildDifficultyButtons();
        RegisterButtonAnimations(root);
    }

    // ── Animations ────────────────────────────────────────────────────────

    protected override IEnumerator OnShow()
    {
        if (_container == null) yield break;
        _container.style.opacity = 0f;
        UIAnimator.SetTranslate(_container, new Vector2(-100f, 0f));
        yield return null;
        yield return UIAnimator.FadeSlideIn(this, _container, new Vector2(-100f, 0f), 0.35f, Ease.OutCubic);
    }

    protected override IEnumerator OnHide()
    {
        if (_container == null) yield break;
        yield return UIAnimator.FadeSlideOut(this, _container, new Vector2(-80f, 0f), 0.22f, Ease.InCubic);
    }

    // ── Navigation ────────────────────────────────────────────────────────

    private void FocusCurrentStep()
    {
        switch (_currentStep)
        {
            case 0: _stepPlayers.Q<Button>()?.Focus();      break;
            case 1: _stepControllers.Q<Button>()?.Focus();  break;
            case 2: _stepDifficulty.Q<Button>()?.Focus();   break;
            case 3: _stepAvatarP1?.Q<Button>()?.Focus();    break;
            case 4: _stepAvatarP2?.Q<Button>()?.Focus();    break;
        }
    }

    private void OnNext()
    {
        if (_isStepTransitioning) return;

        if (_currentStep < TotalSteps - 1)
        {
            var outgoing = GetCurrentStepElement();
            _currentStep++;
            var incoming = GetCurrentStepElement();

            if (_currentStep == 1) RefreshDeviceLabels();
            if (_currentStep == 3) RefreshAvatarStep(0);
            if (_currentStep == 4) RefreshAvatarStep(1);

            StartCoroutine(TransitionStep(outgoing, incoming));
            _btnNext.text = _currentStep == TotalSteps - 1 ? "Confirm" : "Next";
            _btnBack.text = "Previous";
            RefreshStepIndicators();
            ScheduleFocus();
        }
        else
        {
            ConfirmConfig();
        }
    }

    private void OnBack()
    {
        if (_isStepTransitioning) return;

        if (_currentStep > 0)
        {
            var outgoing = GetCurrentStepElement();
            _currentStep--;
            var incoming = GetCurrentStepElement();

            if (_currentStep == 1) RefreshDeviceLabels();
            if (_currentStep == 3) RefreshAvatarStep(0);

            StartCoroutine(TransitionStep(outgoing, incoming, fromRight: false));
            _btnNext.text = _currentStep == TotalSteps - 1 ? "Confirm" : "Next";
            _btnBack.text = _currentStep == 0 ? "Back" : "Previous";
            RefreshStepIndicators();
            ScheduleFocus();
        }
        else
        {
            UIManager.Instance.GoBack();
        }
    }

    private VisualElement GetCurrentStepElement()
    {
        return _currentStep switch
        {
            0 => _stepPlayers,
            1 => _stepControllers,
            2 => _stepDifficulty,
            3 => _stepAvatarP1,
            4 => _stepAvatarP2,
            _ => null
        };
    }

    private void ScheduleFocus()
    {
        var el = GetCurrentStepElement();
        if (el == null) return;
        el.schedule.Execute(() => el.Q<Button>()?.Focus()).StartingIn(50);
    }

    private IEnumerator TransitionStep(VisualElement outgoing, VisualElement incoming, bool fromRight = true)
    {
        if (outgoing == null || incoming == null) yield break;
        _isStepTransitioning = true;

        float direction = fromRight ? 1f : -1f;

        incoming.style.display = DisplayStyle.None;
        yield return UIAnimator.FadeSlideOut(this, outgoing, new Vector2(0f, -15f * direction), 0.18f, Ease.InQuad);

        outgoing.style.display = DisplayStyle.None;

        incoming.style.display = DisplayStyle.Flex;
        incoming.style.opacity = 0f;
        UIAnimator.SetTranslate(incoming, new Vector2(0f, 20f * direction));
        yield return UIAnimator.FadeSlideIn(this, incoming, new Vector2(0f, 20f * direction), 0.22f, Ease.OutCubic);
        _isStepTransitioning = false;
    }

    // ── Step display ──────────────────────────────────────────────────────

    private void RefreshStep()
    {
        _stepPlayers.style.display     = _currentStep == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _stepControllers.style.display = _currentStep == 1 ? DisplayStyle.Flex : DisplayStyle.None;
        _stepDifficulty.style.display  = _currentStep == 2 ? DisplayStyle.Flex : DisplayStyle.None;
        if (_stepAvatarP1 != null) _stepAvatarP1.style.display = _currentStep == 3 ? DisplayStyle.Flex : DisplayStyle.None;
        if (_stepAvatarP2 != null) _stepAvatarP2.style.display = _currentStep == 4 ? DisplayStyle.Flex : DisplayStyle.None;

        if (_headerTitle != null)
            _headerTitle.text = _currentStep == 3 ? "Player 1 — Avatar"
                              : _currentStep == 4 ? "Player 2 — Avatar"
                              : "Game Config";

        switch (_currentStep)
        {
            case 0:
                _stepPlayers.schedule.Execute(() => _stepPlayers.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 1:
                RefreshDeviceLabels();
                _stepControllers.schedule.Execute(() => _stepControllers.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 2:
                _stepDifficulty.schedule.Execute(() => _stepDifficulty.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 3:
                RefreshAvatarStep(0);
                _stepAvatarP1?.schedule.Execute(() => _stepAvatarP1.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 4:
                RefreshAvatarStep(1);
                _stepAvatarP2?.schedule.Execute(() => _stepAvatarP2.Q<Button>()?.Focus()).StartingIn(50);
                break;
        }

        _btnNext.text = _currentStep == TotalSteps - 1 ? "Confirm" : "Next";
        _btnBack.text = _currentStep == 0 ? "Back" : "Previous";

        RefreshStepIndicators();
    }

    private void RefreshStepIndicators()
    {
        RefreshIndicator(_stepIndicator0, 0);
        RefreshIndicator(_stepIndicator1, 1);
        RefreshIndicator(_stepIndicator2, 2);
        if (_stepIndicator3 != null) RefreshIndicator(_stepIndicator3, 3);
        if (_stepIndicator4 != null)
        {
            _stepIndicator4.style.display = _config.playerCount == 2
                ? DisplayStyle.Flex
                : DisplayStyle.None;
            RefreshIndicator(_stepIndicator4, 4);
        }
    }

    private void RefreshIndicator(Label label, int stepIndex)
    {
        if (label == null) return;
        label.RemoveFromClassList("step-indicator--active");
        label.RemoveFromClassList("step-indicator--done");

        if (stepIndex == _currentStep)
            label.AddToClassList("step-indicator--active");
        else if (stepIndex < _currentStep)
            label.AddToClassList("step-indicator--done");
    }

    // ── Player count ──────────────────────────────────────────────────────

    private void SetPlayerCount(int count)
    {
        MenuMusic.Instance.PlayClick();
        _config.playerCount = count;
        RefreshPlayerCount();
        RefreshDeviceLabels();
        RefreshStepIndicators();
        _btnNext.text = _currentStep == TotalSteps - 1 ? "Confirm" : "Next";
        _btnNext.Focus();
    }

    private void RefreshPlayerCount()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.Q<Button>("btn-1-player").EnableInClassList("btn--active",  _config.playerCount == 1);
        root.Q<Button>("btn-2-players").EnableInClassList("btn--active", _config.playerCount == 2);
    }

    // ── Controllers ───────────────────────────────────────────────────────

    private void SwapControllers()
    {
        MenuMusic.Instance.PlayClick();
        (_config.player1DeviceId, _config.player2DeviceId) =
            (_config.player2DeviceId, _config.player1DeviceId);
        RefreshDeviceLabels();
    }

    private void RefreshDeviceLabels()
    {
        _player1DeviceLabel.text = DeviceDisplayName(_config.player1DeviceId);
        _player2DeviceLabel.text = DeviceDisplayName(_config.player2DeviceId);
        _player2Section.style.display = _config.playerCount == 2
            ? DisplayStyle.Flex
            : DisplayStyle.None;
    }

    private string DeviceDisplayName(string deviceId) => deviceId switch
    {
        "keyboard_mouse" => "Keyboard & Mouse",
        "gamepad"        => "Gamepad",
        _                => deviceId
    };

    // ── Difficulty ────────────────────────────────────────────────────────

    private void BuildDifficultyButtons()
    {
        var btnGroup = _stepDifficulty.Q("btn-group");
        btnGroup.Clear();

        foreach (Difficulty difficulty in System.Enum.GetValues(typeof(Difficulty)))
        {
            var btn = new Button();
            btn.text = difficulty.ToString();
            btn.AddToClassList("btn");

            var captured = difficulty;
            btn.clicked += () =>
            {
                MenuMusic.Instance.PlayClick();
                _config.difficulty = captured;
                RefreshDifficulty();
                _btnNext.Focus();
            };

            btnGroup.Add(btn);
        }
    }

    private void RefreshDifficulty()
    {
        var btnGroup = _stepDifficulty.Q("btn-group");
        foreach (var btn in btnGroup.Query<Button>().ToList())
        {
            if (System.Enum.TryParse<Difficulty>(btn.text, out var d))
                btn.EnableInClassList("btn--active", d == _config.difficulty);
        }
    }

    // ── Avatar ────────────────────────────────────────────────────────────

    private void LoadSavedAvatarSelections()
    {
        for (int p = 0; p < 2; p++)
        {
            string json = PlayerPrefs.GetString($"avatar_p{p}", "");
            if (!string.IsNullOrEmpty(json))
            {
                var save = JsonUtility.FromJson<AvatarManager.AvatarSaveData>(json);
                _selectedAvatar[p] = AvatarManager.LoadAvatarById(save.avatarId);
                if (_selectedAvatar[p] != null)
                {
                    _layerMask[p]    = save.layerMask;
                    _colorIndices[p] = (save.colorIndices != null && save.colorIndices.Length > 0)
                        ? save.colorIndices
                        : AvatarManager.GetDefaultColorIndices(_selectedAvatar[p]);
                    _scale[p] = save.scale;
                    continue;
                }
            }

            if (_allAvatars != null && _allAvatars.Length > 0)
            {
                _selectedAvatar[p]  = _allAvatars[0];
                _layerMask[p]       = AvatarManager.GetDefaultLayerMask(_allAvatars[0]);
                _colorIndices[p]    = AvatarManager.GetDefaultColorIndices(_allAvatars[0]);
                _scale[p]           = _allAvatars[0].defaultScale;
            }
        }
    }

    private void BuildAvatarGrids()
    {
        for (int p = 0; p < 2; p++)
        {
            if (_avatarGrids[p] == null || _allAvatars == null) continue;
            _avatarGrids[p].Clear();

            foreach (var avatar in _allAvatars)
            {
                var capturedAvatar = avatar;
                int playerIdx = p;

                var card = new Button { name = "card-" + avatar.avatarId };
                card.AddToClassList("btn");
                card.AddToClassList("avatar-card");

                var thumb = new VisualElement();
                thumb.AddToClassList("avatar-card-thumbnail");
                if (avatar.thumbnail != null)
                    thumb.style.backgroundImage = new StyleBackground(avatar.thumbnail);
                card.Add(thumb);

                var nameLabel = new Label(avatar.displayName);
                nameLabel.AddToClassList("avatar-card-name");
                card.Add(nameLabel);

                card.clicked += () => SelectAvatar(playerIdx, capturedAvatar);
                _avatarGrids[p].Add(card);
            }
        }
    }

    private void SelectAvatar(int p, AvatarData avatar)
    {
        MenuMusic.Instance.PlayClick();
        _selectedAvatar[p]  = avatar;
        _layerMask[p]       = AvatarManager.GetDefaultLayerMask(avatar);
        _colorIndices[p]    = AvatarManager.GetDefaultColorIndices(avatar);
        _scale[p]           = avatar.defaultScale;
        if (_scaleSliders[p] != null) _scaleSliders[p].SetValueWithoutNotify(_scale[p]);
        RefreshAvatarStep(p);
    }

    private void RefreshAvatarStep(int p)
    {
        var avatar = _selectedAvatar[p];

        if (_avatarNameLabels[p] != null)
            _avatarNameLabels[p].text = avatar != null ? avatar.displayName : "—";

        if (_scaleSliders[p] != null)
            _scaleSliders[p].SetValueWithoutNotify(_scale[p]);

        if (_avatarGrids[p] != null)
            foreach (var card in _avatarGrids[p].Query<Button>().ToList())
                card.EnableInClassList("btn--active", avatar != null && card.name == "card-" + avatar.avatarId);

        BuildLayerToggles(p);
        BuildColorPickers(p);
    }

    private void BuildLayerToggles(int p)
    {
        if (_layerToggleEls[p] == null) return;
        _layerToggleEls[p].Clear();
        var avatar = _selectedAvatar[p];
        if (avatar?.layerToggles == null) return;

        for (int i = 0; i < avatar.layerToggles.Length; i++)
        {
            int  bit       = i;
            int  playerIdx = p;
            bool isActive  = (_layerMask[p] & (1 << bit)) != 0;

            var toggle = new Toggle(avatar.layerToggles[i].displayName);
            toggle.value = isActive;
            toggle.AddToClassList("avatar-layer-toggle-check");
            toggle.RegisterValueChangedCallback(evt =>
            {
                MenuMusic.Instance.PlayClick();
                if (evt.newValue)
                    _layerMask[playerIdx] |= (1 << bit);
                else
                    _layerMask[playerIdx] &= ~(1 << bit);
            });
            _layerToggleEls[p].Add(toggle);
        }
    }

    private void BuildColorPickers(int p)
    {
        if (_colorRegionEls[p] == null) return;
        _colorRegionEls[p].Clear();
        var avatar = _selectedAvatar[p];
        if (avatar?.colorRegions == null) return;

        for (int r = 0; r < avatar.colorRegions.Length; r++)
        {
            int regionIdx = r;
            var region    = avatar.colorRegions[r];
            if (region.palette == null || region.palette.Length == 0) continue;

            var row = new VisualElement();
            row.AddToClassList("avatar-color-row");

            var regionLabel = new Label(region.regionName);
            regionLabel.AddToClassList("avatar-color-label");
            row.Add(regionLabel);

            var swatchRow = new VisualElement();
            swatchRow.AddToClassList("avatar-color-swatches");

            for (int c = 0; c < region.palette.Length; c++)
            {
                int   colorIdx = c;
                Color color    = region.palette[c];
                int   playerIdx = p;

                var swatch = new Button();
                swatch.AddToClassList("avatar-swatch");
                swatch.style.backgroundColor = new StyleColor(color);

                bool isSelected = _colorIndices[p] != null
                    && regionIdx < _colorIndices[p].Length
                    && _colorIndices[p][regionIdx] == colorIdx;
                swatch.EnableInClassList("avatar-swatch--selected", isSelected);

                var capturedSwatchRow = swatchRow;
                swatch.clicked += () =>
                {
                    MenuMusic.Instance.PlayClick();
                    EnsureColorIndicesSize(playerIdx, regionIdx + 1);
                    _colorIndices[playerIdx][regionIdx] = colorIdx;
                    foreach (var s in capturedSwatchRow.Children())
                        s.RemoveFromClassList("avatar-swatch--selected");
                    swatch.AddToClassList("avatar-swatch--selected");
                };

                swatchRow.Add(swatch);
            }

            row.Add(swatchRow);
            _colorRegionEls[p].Add(row);
        }
    }

    private void EnsureColorIndicesSize(int p, int minSize)
    {
        var current = _colorIndices[p];
        if (current != null && current.Length >= minSize) return;
        var newArr = new int[minSize];
        if (current != null) System.Array.Copy(current, newArr, current.Length);
        _colorIndices[p] = newArr;
    }

    // ── Confirm ───────────────────────────────────────────────────────────

    private void ConfirmConfig()
    {
        int playerCount = Mathf.Max(1, _config.playerCount);
        for (int p = 0; p < playerCount; p++)
        {
            if (_selectedAvatar[p] == null) continue;
            AvatarManager.SaveToPrefs(
                p,
                _selectedAvatar[p],
                _layerMask[p],
                _colorIndices[p] ?? AvatarManager.GetDefaultColorIndices(_selectedAvatar[p]),
                _scale[p]);
        }

        GameSessionManager.Instance.ApplyConfig(_config);
        UIManager.Instance.ShowPanel("loading");
    }
}
