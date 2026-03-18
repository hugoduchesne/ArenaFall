using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputController : NetworkBehaviour
{
    private PlayerInput _playerInput;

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

        string playerId = NetworkManager.Singleton.IsHost ? "host" : "client";
        InputManager.Instance.Initialize(_playerInput, playerId);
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

    public Vector2 GetMove() => InputManager.Instance.GetMove();

    public Vector2 GetAim() => InputManager.Instance.GetAim();

    public bool IsPressed(EAction action) => InputManager.Instance.IsPressed(action);

    public bool IsDown(EAction action) => InputManager.Instance.IsDown(action);

    public bool IsReleased(EAction action) => InputManager.Instance.IsReleased(action);

    public void StartRebind(EAction action, int bindingIndex, Action onComplete = null)
        => InputManager.Instance.StartRebind(action, bindingIndex, onComplete);

    public string GetBindingDisplayString(EAction action, int bindingIndex = 0)
        => InputManager.Instance.GetBindingDisplayString(action, bindingIndex);
}
