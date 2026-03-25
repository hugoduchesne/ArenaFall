using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputController : MonoBehaviour
{
    [System.Serializable]
    private class BindingOverrideList
    {
        public List<BindingOverrideEntry> bindings;
    }

    [System.Serializable]
    private class BindingOverrideEntry
    {
        public string id;
        public string path;
    }

    private PlayerInput _playerInput;

    [SerializeField] private string playerId = "player1";
    private string _deviceId = "keyboard_mouse";

    private ControlProfile _activeProfile;
    private InputProfileSaver _saver;

    private InputAction _moveAction;
    private InputAction _comboAttackAction;
    private InputAction _fireBallAction;
    private InputAction _pauseAction;
    private bool _initialized = false;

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
        if (!_initialized)
            Initialize(playerId, playerId == "player2" ? "gamepad" : "keyboard_mouse");

        InputManager.Instance.OnProfileSaved += OnProfileUpdated;
    }

    public void Initialize(string pid, string deviceId)
    {
        playerId  = pid;
        _deviceId = deviceId;
        _initialized = true;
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

        if (_deviceId == "any")
        {
            string primaryId = GameSessionManager.Instance.Config.player1DeviceId;
            string otherId = primaryId == "keyboard_mouse" ? "gamepad" : "keyboard_mouse";

            // Charger other EN PREMIER, primary EN DERNIER (priorité au primary)
            var otherProfile = _saver.Load(otherId);
            ApplyBindingOverrides(otherProfile.bindingOverridesJson);

            _activeProfile = _saver.Load(primaryId);
            ApplyBindingOverrides(_activeProfile.bindingOverridesJson);
        }
        else
        {
            _activeProfile = _saver.Load(_deviceId);
            ApplyBindingOverrides(_activeProfile.bindingOverridesJson);
        }

        // Référencer les actions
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
        if (_deviceId == "gamepad")
        {
            if (Gamepad.all.Count > 0)
                _playerInput.SwitchCurrentControlScheme("Gamepad", Gamepad.all[0]);
            else
                Debug.LogWarning("[PIC] Aucun gamepad connecté !");
        }
        else if (_deviceId == "keyboard_mouse")
        {
            if (Keyboard.current != null && Mouse.current != null)
                _playerInput.SwitchCurrentControlScheme("Keyboard&Mouse", Keyboard.current, Mouse.current);
        }
    }

    private void OnDestroy()
    {
        _playerInput?.DeactivateInput();
        if (InputManager.Instance != null)
            InputManager.Instance.OnProfileSaved -= OnProfileUpdated;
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

    public bool IsGamepad() => _deviceId == "gamepad";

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

        _activeProfile.deviceId = _deviceId;
        _saver.Save(_activeProfile);

        if (InputManager.Instance != null)
            InputManager.Instance.SaveProfile(_activeProfile);
    }

    private void ApplyBindingOverrides(string bindingOverridesJson)
    {
        if (string.IsNullOrEmpty(bindingOverridesJson)) return;

        var overrideData = JsonUtility.FromJson<BindingOverrideList>(bindingOverridesJson);
        if (overrideData?.bindings == null) return;

        foreach (var overrideEntry in overrideData.bindings)
        {
            foreach (var action in _playerInput.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (action.bindings[i].id.ToString() == overrideEntry.id)
                    {
                        action.ApplyBindingOverride(i, overrideEntry.path);
                        break;
                    }
                }
            }
        }
    }

    private void OnProfileUpdated(ControlProfile profile)
    {
        // Recharger seulement si c'est notre device
        if (_deviceId == "any")
        {
            string primaryId = GameSessionManager.Instance.Config.player1DeviceId;
            if (profile.deviceId == primaryId ||
                profile.deviceId == (primaryId == "keyboard_mouse" ? "gamepad" : "keyboard_mouse"))
            {
                ReloadBindings();
            }
        }
        else if (profile.deviceId == _deviceId)
        {
            ReloadBindings();
        }
    }

    private void ReloadBindings()
    {
        if (_deviceId == "any")
        {
            string primaryId = GameSessionManager.Instance.Config.player1DeviceId;
            string otherId = primaryId == "keyboard_mouse" ? "gamepad" : "keyboard_mouse";

            var otherProfile = _saver.Load(otherId);
            ApplyBindingOverrides(otherProfile.bindingOverridesJson);

            _activeProfile = _saver.Load(primaryId);
            ApplyBindingOverrides(_activeProfile.bindingOverridesJson);
        }
        else
        {
            _activeProfile = _saver.Load(_deviceId);
            ApplyBindingOverrides(_activeProfile.bindingOverridesJson);
        }

        Debug.Log($"[PIC] Bindings rechargés pour {_deviceId}");
}
}
