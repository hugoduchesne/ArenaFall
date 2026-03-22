using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputController : MonoBehaviour
{
    private PlayerInput _playerInput;

    [SerializeField] private string playerId = "player1";

    private ControlProfile _activeProfile;
    private InputProfileSaver _saver;

    private InputAction _moveAction;
    private InputAction _comboAttackAction;
    private InputAction _fireBallAction;
    private InputAction _pauseAction;

    private readonly Dictionary<EAction, InputAction> _actions = new();

    public string PlayerId => playerId;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _saver = GetComponent<InputProfileSaver>();

        if (_saver == null)
            _saver = gameObject.AddComponent<InputProfileSaver>();

        if (_playerInput == null)
        {
            Debug.LogError("PlayerInput component is missing.");
            return;
        }

        _playerInput.enabled = true;
        _playerInput.ActivateInput();
    }

    private void Start()
    {
        InitializeLocal();
    }

    private void InitializeLocal()
    {
        if (_playerInput.actions == null)
        {
            Debug.LogError("PlayerInput.actions est null.");
            return;
        }

        var clonedActions = Instantiate(_playerInput.actions);
        _playerInput.actions = clonedActions;

        _activeProfile = new ControlProfile
        {
            moveAxisSettings = new AxisSettings { deadZone = 0.1f }
        };

        ApplyDefaultControlScheme();

        // Déduire le deviceId depuis le playerId plutôt que IsGamepad()
        // car le scheme n'est pas encore fiable à ce stade
        string deviceId = playerId == "player2" ? "gamepad" : "keyboard_mouse";
        Debug.Log($"[PIC] DeviceId déduit depuis playerId '{playerId}' : {deviceId}");

        _activeProfile = _saver.Load(deviceId);
        Debug.Log($"[PIC] BindingOverrides chargés : '{_activeProfile.bindingOverridesJson}'");

        if (!string.IsNullOrEmpty(_activeProfile.bindingOverridesJson))
        {
            _playerInput.actions.LoadBindingOverridesFromJson(_activeProfile.bindingOverridesJson);
            Debug.Log($"[PIC] Overrides appliqués ✓");
        }

        _moveAction        = _playerInput.actions["Move"];
        _comboAttackAction = _playerInput.actions["Attack"];
        _fireBallAction    = _playerInput.actions["FireBall"];
        _pauseAction       = _playerInput.actions["Pause"];

        _actions[EAction.Move]        = _moveAction;
        _actions[EAction.ComboAttack] = _comboAttackAction;
        _actions[EAction.FireBall]    = _fireBallAction;
        _actions[EAction.Pause]       = _pauseAction;
    }

    private void ApplyDefaultControlScheme()
    {
        if (!string.IsNullOrEmpty(_activeProfile.devicePath))
        {
            InputDevice matchedDevice = null;

            foreach (var device in InputSystem.devices)
            {
                if (device.path == _activeProfile.devicePath)
                {
                    matchedDevice = device;
                    break;
                }
            }

            if (matchedDevice != null)
            {
                if (matchedDevice is Gamepad)
                    _playerInput.SwitchCurrentControlScheme("Gamepad", matchedDevice);
                else
                    _playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", matchedDevice);

                return;
            }
        }

        if (playerId == "player1")
        {
            if (Keyboard.current != null && Mouse.current != null)
                _playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", Keyboard.current, Mouse.current);
        }
        else if (playerId == "player2")
        {
            if (Gamepad.all.Count > 0)
                _playerInput.SwitchCurrentControlScheme("Gamepad", Gamepad.all[0]);
        }
    }

    private void OnDestroy()
    {
        if (_playerInput != null)
        {
            _playerInput.DeactivateInput();
        }
    }

    public Vector2 GetMove()
    {
        if (_moveAction == null) return Vector2.zero;

        Vector2 raw = _moveAction.ReadValue<Vector2>();
        AxisSettings s = _activeProfile.moveAxisSettings;
        raw.x *= s.invertX ? -1f : 1f;
        raw.y *= s.invertY ? -1f : 1f;
        return raw;
    }

    public bool IsPressed(EAction action)
    {
        if (!_actions.TryGetValue(action, out var inputAction)) return false;
        return inputAction.IsPressed();
    }

    public bool IsDown(EAction action)
    {
        if (!_actions.TryGetValue(action, out var inputAction)) return false;
        return inputAction.WasPressedThisFrame();
    }

    public bool IsReleased(EAction action)
    {
        if (!_actions.TryGetValue(action, out var inputAction)) return false;
        return inputAction.WasReleasedThisFrame();
    }

    public bool IsGamepad()
    {
        if (_playerInput == null) return false;
        return _playerInput.currentControlScheme == "Gamepad";
    }

    public void SetAxisSettings(AxisSettings settings)
    {
        _activeProfile.moveAxisSettings = settings;
        SaveProfile();
    }

    public AxisSettings GetAxisSettings()
    {
        return _activeProfile.moveAxisSettings;
    }

    public void StartRebind(EAction action, int bindingIndex, Action onComplete = null)
    {
        if (!_actions.TryGetValue(action, out var inputAction)) return;
        if (bindingIndex < 0 || bindingIndex >= inputAction.bindings.Count) return;

        inputAction.Disable();
        inputAction.PerformInteractiveRebinding(bindingIndex)
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(op =>
            {
                op.Dispose();
                inputAction.Enable();
                SaveProfile();
                onComplete?.Invoke();
            })
            .OnCancel(op =>
            {
                op.Dispose();
                inputAction.Enable();
            })
            .Start();
    }

    public string GetBindingDisplayString(EAction action, int bindingIndex = 0)
    {
        if (!_actions.TryGetValue(action, out var inputAction)) return string.Empty;
        if (bindingIndex < 0 || bindingIndex >= inputAction.bindings.Count) return string.Empty;
        return inputAction.GetBindingDisplayString(bindingIndex);
    }

    public void ResetBindings()
    {
        if (_playerInput == null) return;

        foreach (var action in _playerInput.actions)
            action.RemoveAllBindingOverrides();

        _activeProfile.bindingOverridesJson = string.Empty;
        SaveProfile();
    }

    public void SwitchDevice(string devicePath)
    {
        _activeProfile.devicePath = devicePath;
        SaveProfile();
    }

    private void SaveProfile()
    {
        if (_playerInput != null)
            _activeProfile.bindingOverridesJson = _playerInput.actions.SaveBindingOverridesAsJson();

        string deviceId = IsGamepad() ? "gamepad" : "keyboard_mouse";
        _activeProfile.deviceId = deviceId;
        _saver.Save(_activeProfile);

        // Sync avec InputManager si disponible
        if (InputManager.Instance != null)
            InputManager.Instance.SaveProfile(_activeProfile);
    }
}
