using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private PlayerInput _playerInput;
    private ControlProfile _activeProfile;
    private InputProfileSaver _saver;

    private InputAction _moveAction;
    private InputAction _aimAction;
    private InputAction _comboAttackAction;
    private InputAction _fireBallAction;
    private InputAction _pauseAction;

    private readonly Dictionary<EAction, InputAction> _actions = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _saver = GetComponent<InputProfileSaver>() ?? gameObject.AddComponent<InputProfileSaver>();
    }

    // Appelé par PlayerInputController dans OnNetworkSpawn, après activation de PlayerInput
    public void Initialize(PlayerInput playerInput, string playerId)
    {
        _playerInput = playerInput;
        _activeProfile = _saver.Load(playerId);

        // Isoler l'InputActionAsset pour éviter les conflits host+client sur le même PC
        var clonedActions = UnityEngine.Object.Instantiate(_playerInput.actions);
        _playerInput.actions = clonedActions;

        // Réappliquer les binding overrides sauvegardés
        if (!string.IsNullOrEmpty(_activeProfile.bindingOverridesJson))
            _playerInput.actions.LoadBindingOverridesFromJson(_activeProfile.bindingOverridesJson);

        // Pairing explicite du device — CRITIQUE pour host+client sur le même PC
        if (!string.IsNullOrEmpty(_activeProfile.devicePath))
        {
            var device = InputSystem.devices
                .FirstOrDefault(d => d.path == _activeProfile.devicePath);
            if (device != null)
                _playerInput.SwitchCurrentControlScheme(
                    device is Gamepad ? "Gamepad" : "Keyboard&Mouse",
                    device
                );
        }
        else
        {
            bool isHost = NetworkManager.Singleton.IsHost;
            if (!isHost && Gamepad.all.Count > 0)
                _playerInput.SwitchCurrentControlScheme("Gamepad", Gamepad.all[0]);
            else
                _playerInput.SwitchCurrentControlScheme("Keyboard&Mouse",
                    Keyboard.current, Mouse.current);
        }

        _moveAction        = _playerInput.actions["Move"];
        _aimAction         = _playerInput.actions["Aim"];
        _comboAttackAction = _playerInput.actions["Attack"];
        _fireBallAction    = _playerInput.actions["FireBall"];
        _pauseAction       = _playerInput.actions["Pause"];

        _actions[EAction.Move]        = _moveAction;
        _actions[EAction.Aim]         = _aimAction;
        _actions[EAction.ComboAttack] = _comboAttackAction;
        _actions[EAction.FireBall]    = _fireBallAction;
        _actions[EAction.Pause]       = _pauseAction;
    }

    // Applique sensitivity + inversion depuis le profil actif
    public Vector2 GetMove()
    {
        if (_moveAction == null) return Vector2.zero;
        Vector2 raw = _moveAction.ReadValue<Vector2>();
        AxisSettings s = _activeProfile.moveAxisSettings;
        raw.x *= s.invertX ? -s.sensitivity : s.sensitivity;
        raw.y *= s.invertY ? -s.sensitivity : s.sensitivity;
        return raw;
    }

    public Vector2 GetAim()
    {
        if (_aimAction == null) return Vector2.zero;
        return _aimAction.ReadValue<Vector2>();
    }

    public bool IsPressed(EAction action)
    {
        if (!_actions.TryGetValue(action, out var a)) return false;
        return a.IsPressed();
    }

    public bool IsDown(EAction action)
    {
        if (!_actions.TryGetValue(action, out var a)) return false;
        return a.WasPressedThisFrame();
    }

    public bool IsReleased(EAction action)
    {
        if (!_actions.TryGetValue(action, out var a)) return false;
        return a.WasReleasedThisFrame();
    }

    public void SetAxisSettings(AxisSettings settings)
    {
        _activeProfile.moveAxisSettings = settings;
        SaveProfile();
    }

    public AxisSettings GetAxisSettings() => _activeProfile.moveAxisSettings;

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
            .OnCancel(op => { op.Dispose(); inputAction.Enable(); })
            .Start();
    }

    public string GetBindingDisplayString(EAction action, int bindingIndex = 0)
    {
        if (!_actions.TryGetValue(action, out var a)) return string.Empty;
        if (bindingIndex < 0 || bindingIndex >= a.bindings.Count) return string.Empty;
        return a.GetBindingDisplayString(bindingIndex);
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
        _saver.Save(_activeProfile);
    }
}
