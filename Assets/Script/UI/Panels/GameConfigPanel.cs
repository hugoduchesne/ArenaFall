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

    // Difficulty
    private Button _btnNormal;
    private Button _btnHard;

    // Footer
    private Button _btnBack;
    private Button _btnNext;

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        // Config fraîche
        _config = new GameSessionConfig();
        _currentStep = 0;

        // Steps
        _stepPlayers     = root.Q("step-players");
        _stepControllers = root.Q("step-controllers");
        _stepDifficulty  = root.Q("step-difficulty");

        // Step indicators
        _stepIndicator0 = root.Q<Label>("step-0");
        _stepIndicator1 = root.Q<Label>("step-1");
        _stepIndicator2 = root.Q<Label>("step-2");

        // Controllers
        _player1DeviceLabel = root.Q<Label>("label-player1-device");
        _player2DeviceLabel = root.Q<Label>("label-player2-device");
        _player2Section     = root.Q("player2-section");

        // Difficulty
        _btnNormal = root.Q<Button>("btn-difficulty-normal");
        _btnHard   = root.Q<Button>("btn-difficulty-hard");

        // Footer
        _btnBack = root.Q<Button>("btn-back");
        _btnNext = root.Q<Button>("btn-next");

        // Bindings — Player count
        root.Q<Button>("btn-1-player").clicked  += () => SetPlayerCount(1);
        root.Q<Button>("btn-2-players").clicked += () => SetPlayerCount(2);

        // Bindings — Swap
        root.Q<Button>("btn-swap").clicked += SwapControllers;

        // Bindings — Difficulty
        _btnNormal.clicked += () => SetDifficulty(Difficulty.Normal);
        _btnHard.clicked   += () => SetDifficulty(Difficulty.Hard);

        // Bindings — Footer
        _btnBack.clicked += OnBack;
        _btnNext.clicked += OnNext;

        // État initial
        RefreshStep();
        RefreshPlayerCount();
        RefreshDeviceLabels();
        RefreshDifficulty();
    }

    // ─── NAVIGATION ───────────────────────────────────────────────────

    private void OnNext()
    {
        if (_currentStep < TotalSteps - 1)
        {
            _currentStep++;
            RefreshStep();
        }
        else
        {
            ConfirmConfig();
        }
    }

    private void OnBack()
    {
        if (_currentStep > 0)
        {
            _currentStep--;
            RefreshStep();
        }
        else
        {
            UIManager.Instance.GoBack();
        }
    }

    // ─── STEP ─────────────────────────────────────────────────────────

    private void RefreshStep()
    {
        // Cacher toutes les étapes
        _stepPlayers.style.display     = DisplayStyle.None;
        _stepControllers.style.display = DisplayStyle.None;
        _stepDifficulty.style.display  = DisplayStyle.None;

        // Montrer l'étape active
        switch (_currentStep)
        {
            case 0:
                _stepPlayers.style.display = DisplayStyle.Flex;
                break;
            case 1:
                _stepControllers.style.display = DisplayStyle.Flex;
                RefreshDeviceLabels();
                break;
            case 2:
                _stepDifficulty.style.display = DisplayStyle.Flex;
                break;
        }

        // Bouton next
        _btnNext.text = _currentStep == TotalSteps - 1 ? "Confirm" : "Next";

        // Bouton back
        _btnBack.text = _currentStep == 0 ? "Back" : "Previous";

        // Step indicators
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

    // ─── PLAYER COUNT ─────────────────────────────────────────────────

    private void SetPlayerCount(int count)
    {
        _config.playerCount = count;
        RefreshPlayerCount();
    }

    private void RefreshPlayerCount()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.Q<Button>("btn-1-player").EnableInClassList("btn--active",  _config.playerCount == 1);
        root.Q<Button>("btn-2-players").EnableInClassList("btn--active", _config.playerCount == 2);
    }

    // ─── CONTROLLERS ──────────────────────────────────────────────────

    private void SwapControllers()
    {
        (_config.player1DeviceId, _config.player2DeviceId) =
            (_config.player2DeviceId, _config.player1DeviceId);

        RefreshDeviceLabels();
    }

    private void RefreshDeviceLabels()
    {
        _player1DeviceLabel.text = DeviceDisplayName(_config.player1DeviceId);
        _player2DeviceLabel.text = DeviceDisplayName(_config.player2DeviceId);

        // Montrer/cacher Player 2 selon le nombre de joueurs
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

    // ─── DIFFICULTY ───────────────────────────────────────────────────

    private void SetDifficulty(Difficulty difficulty)
    {
        _config.difficulty = difficulty;
        RefreshDifficulty();
    }

    private void RefreshDifficulty()
    {
        _btnNormal.EnableInClassList("btn--active", _config.difficulty == Difficulty.Normal);
        _btnHard.EnableInClassList("btn--active",   _config.difficulty == Difficulty.Hard);
    }

    // ─── CONFIRM ──────────────────────────────────────────────────────

    private void ConfirmConfig()
    {
        GameSessionManager.Instance.ApplyConfig(_config);

        // TODO: Écran de chargement
        //UIManager.Instance.ShowPanel("loading");

        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
    }
}
