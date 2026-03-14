using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputController : NetworkBehaviour
{
    private PlayerInput _playerInput;
    private InputAction _moveAction;
    private InputAction _comboAttackAction;
    private InputAction _fireBallAction;

    private readonly Dictionary<EAction, InputAction> _actions = new();

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        
        if (_playerInput != null)
        {
            _playerInput.enabled = false;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        
        if (_playerInput == null)
        {
            _playerInput = GetComponent<PlayerInput>();
        }

        if (!IsOwner)
        {
            if (_playerInput != null)
            {
                _playerInput.enabled = false;
            }
            enabled = false;
            return;
        }

        _playerInput.enabled = true;
        _playerInput.ActivateInput();

        _moveAction = _playerInput.actions["Move"];
        _comboAttackAction = _playerInput.actions["Attack"];
        _fireBallAction = _playerInput.actions["FireBall"];

        _actions[EAction.Move] = _moveAction;
        _actions[EAction.ComboAttack] = _comboAttackAction;
        _actions[EAction.FireBall] = _fireBallAction;
    }
    
    public override void OnNetworkDespawn()
    {
        if (_playerInput != null)
        {
            _playerInput.DeactivateInput();
            _playerInput.enabled = false;
        }

        base.OnNetworkDespawn();
    }

    public Vector2 GetMove()
    {
        if (!IsOwner || _moveAction == null)
            return Vector2.zero;

        return _moveAction.ReadValue<Vector2>();
    }

    public bool IsPressed(EAction action)
    {
        if (!IsOwner) return false;
        if (!_actions.TryGetValue(action, out InputAction inputAction)) return false;

        return inputAction.IsPressed();
    }

    public bool IsDown(EAction action)
    {
        if (!IsOwner) return false;
        if (!_actions.TryGetValue(action, out InputAction inputAction)) return false;

        return inputAction.WasPressedThisFrame();
    }

    public bool IsReleased(EAction action)
    {
        if (!IsOwner) return false;
        if (!_actions.TryGetValue(action, out InputAction inputAction)) return false;

        return inputAction.WasReleasedThisFrame();
    }

    public void StartRebind(EAction action, int bindingIndex, Action onComplete = null)
    {
        if (!IsOwner) return;
        if (!_actions.TryGetValue(action, out InputAction inputAction)) return;
        if (bindingIndex < 0 || bindingIndex >= inputAction.bindings.Count) return;

        inputAction.Disable();

        inputAction.PerformInteractiveRebinding(bindingIndex)
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(operation =>
            {
                operation.Dispose();
                inputAction.Enable();
                SaveBindings();
                onComplete?.Invoke();
            })
            .OnCancel(operation =>
            {
                operation.Dispose();
                inputAction.Enable();
            })
            .Start();
    }

    public string GetBindingDisplayString(EAction action, int bindingIndex = 0)
    {
        if (!_actions.TryGetValue(action, out InputAction inputAction))
            return string.Empty;

        if (bindingIndex < 0 || bindingIndex >= inputAction.bindings.Count)
            return string.Empty;

        return inputAction.GetBindingDisplayString(bindingIndex);
    }

    public void SaveBindings()
    {
        if (_playerInput == null) return;

        string rebinds = _playerInput.actions.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString("input_rebinds", rebinds);
        PlayerPrefs.Save();
    }

    public void LoadBindings()
    {
        if (_playerInput == null) return;

        if (!PlayerPrefs.HasKey("input_rebinds"))
            return;

        string rebinds = PlayerPrefs.GetString("input_rebinds");
        _playerInput.actions.LoadBindingOverridesFromJson(rebinds);
    }

    public void ResetBindings()
    {
        if (_playerInput == null) return;

        foreach (InputAction action in _playerInput.actions)
        {
            action.RemoveAllBindingOverrides();
        }

        PlayerPrefs.DeleteKey("input_rebinds");
    }

    private void Start()
    {
        if (IsOwner)
        {
            LoadBindings();
        }
    }
}