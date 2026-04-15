using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class GameConfigPanel : BasePanel
{
    public override string PanelId => "game-config";

    private GameSessionConfig _config;
    private int _currentStep = 0;
    private const int TotalSteps = 3;

    // Steps
    private VisualElement _stepPlayers;
    private VisualElement _stepControllers;
    private VisualElement _stepDifficulty;

    // Step indicator labels
    private Label _stepIndicator0;
    private Label _stepIndicator1;
    private Label _stepIndicator2;

    // Controllers
    private Label _player1DeviceLabel;
    private Label _player2DeviceLabel;
    private VisualElement _player2Section;

    // Footer
    private Button _btnBack;
    private Button _btnNext;

    // Container principal
    private VisualElement _container;

    // Gamepad navigation
    private float _inputCooldown = 0f;
    private const float InputCooldownDuration = 0.2f;
    private bool _isStepTransitioning;

    // Gamepad navigation handler.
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

    // Initialization.
    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        _config = new GameSessionConfig();
        _currentStep = 0;

        _container       = root.Q<VisualElement>("container");
        _stepPlayers     = root.Q("step-players");
        _stepControllers = root.Q("step-controllers");
        _stepDifficulty  = root.Q("step-difficulty");

        _stepIndicator0 = root.Q<Label>("step-0");
        _stepIndicator1 = root.Q<Label>("step-1");
        _stepIndicator2 = root.Q<Label>("step-2");

        _player1DeviceLabel = root.Q<Label>("label-player1-device");
        _player2DeviceLabel = root.Q<Label>("label-player2-device");
        _player2Section     = root.Q("player2-section");

        _btnBack = root.Q<Button>("btn-back");
        _btnNext = root.Q<Button>("btn-next");

        root.Q<Button>("btn-1-player").clicked  += () => SetPlayerCount(1);
        root.Q<Button>("btn-2-players").clicked += () => SetPlayerCount(2);
        root.Q<Button>("btn-swap").clicked      += SwapControllers;

        _btnBack.RegisterCallback<ClickEvent>(evt =>
        {
            MenuMusic.Instance.PlayClick();
            // Ignorer si vient d'un gamepad submit
            if (evt.pointerId == PointerId.mousePointerId)
                OnBack();
        });

        _btnNext.RegisterCallback<ClickEvent>(evt =>
        {
            MenuMusic.Instance.PlayClick();
            if (evt.pointerId == PointerId.mousePointerId)
                OnNext();
        });

        RefreshStep();
        RefreshDeviceLabels();
        BuildDifficultyButtons();

        RegisterButtonAnimations(root);
    }

    protected override IEnumerator OnShow()
    {
        if (_container == null) yield break;

        // État initial
        _container.style.opacity = 0f;
        UIAnimator.SetTranslate(_container, new Vector2(-100f, 0f));

        yield return null;

        // Slide in depuis la gauche (Slow In / Slow Out)
        yield return UIAnimator.FadeSlideIn(this, _container, new Vector2(-100f, 0f), 0.35f, Ease.OutCubic);
    }

    protected override IEnumerator OnHide()
    {
        if (_container == null) yield break;
        yield return UIAnimator.FadeSlideOut(this, _container, new Vector2(-80f, 0f), 0.22f, Ease.InCubic);
    }

    // Navigation logic.
    private void FocusCurrentStep()
    {
        switch (_currentStep)
        {
            case 0: _stepPlayers.Q<Button>()?.Focus();     break;
            case 1: _stepControllers.Q<Button>()?.Focus(); break;
            case 2: _stepDifficulty.Q<Button>()?.Focus();  break;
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

            if (_currentStep == 1)
                RefreshDeviceLabels();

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

            if (_currentStep == 1)
                RefreshDeviceLabels();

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
            _ => null
        };
    }

    private void ScheduleFocus()
    {
        var el = GetCurrentStepElement();
        if (el == null) return;
        el.schedule.Execute(() => el.Q<Button>()?.Focus()).StartingIn(50);
    }

    /// Animated transition between wizard steps: exiting slides up/down, entering slides in opposite direction.
    private IEnumerator TransitionStep(VisualElement outgoing, VisualElement incoming, bool fromRight = true)
    {
        if (outgoing == null || incoming == null) yield break;
        _isStepTransitioning = true;

        float direction = fromRight ? 1f : -1f;

        // Keep incoming hidden during outgoing animation to avoid content overlap/flicker.
        incoming.style.display = DisplayStyle.None;

        // Sortant : fondu + glissement.
        yield return UIAnimator.FadeSlideOut(this, outgoing, new Vector2(0f, -15f * direction), 0.18f, Ease.InQuad);

        // Cacher le sortant
        outgoing.style.display = DisplayStyle.None;

        // Préparer l'entrant
        incoming.style.display = DisplayStyle.Flex;
        incoming.style.opacity = 0f;
        UIAnimator.SetTranslate(incoming, new Vector2(0f, 20f * direction));

        // Entrant : slide depuis le bas (Follow Through)
        yield return UIAnimator.FadeSlideIn(this, incoming, new Vector2(0f, 20f * direction), 0.22f, Ease.OutCubic);
        _isStepTransitioning = false;
    }

    // Step display and refresh.
    private void RefreshStep()
    {
        _stepPlayers.style.display     = _currentStep == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _stepControllers.style.display = _currentStep == 1 ? DisplayStyle.Flex : DisplayStyle.None;
        _stepDifficulty.style.display  = _currentStep == 2 ? DisplayStyle.Flex : DisplayStyle.None;

        switch (_currentStep)
        {
            case 0:
                _stepPlayers.schedule.Execute(() =>
                    _stepPlayers.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 1:
                RefreshDeviceLabels();
                _stepControllers.schedule.Execute(() =>
                    _stepControllers.Q<Button>()?.Focus()).StartingIn(50);
                break;
            case 2:
                _stepDifficulty.schedule.Execute(() =>
                    _stepDifficulty.Q<Button>()?.Focus()).StartingIn(50);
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
    }

    private void RefreshIndicator(Label label, int stepIndex)
    {
        label.RemoveFromClassList("step-indicator--active");
        label.RemoveFromClassList("step-indicator--done");

        if (stepIndex == _currentStep)
            label.AddToClassList("step-indicator--active");
        else if (stepIndex < _currentStep)
            label.AddToClassList("step-indicator--done");
    }

    // Player count.
    private void SetPlayerCount(int count)
    {
        MenuMusic.Instance.PlayClick();
        _config.playerCount = count;
        RefreshPlayerCount();
        RefreshDeviceLabels();
        _btnNext.Focus();
    }

    private void RefreshPlayerCount()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.Q<Button>("btn-1-player").EnableInClassList("btn--active",  _config.playerCount == 1);
        root.Q<Button>("btn-2-players").EnableInClassList("btn--active", _config.playerCount == 2);
    }

    // Controllers.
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

    // Difficulty selection.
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

    // Confirm and start game.
    private void ConfirmConfig()
    {
        GameSessionManager.Instance.ApplyConfig(_config);
        UIManager.Instance.ShowPanel("loading");
    }
}
