using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputController : MonoBehaviour
{
    private PlayerInput _playerInput;

    [SerializeField] private string playerId = "player1";

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();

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
        if (InputManager.Instance == null)
        {
            Debug.LogError("InputManager.Instance is null.");
            return;
        }

        InputManager.Instance.Initialize(_playerInput, playerId);
    }

    private void OnDestroy()
    {
        if (_playerInput != null)
        {
            _playerInput.DeactivateInput();
        }
    }

    public Vector2 GetMove() => InputManager.Instance.GetMove();

    public bool IsPressed(EAction action) => InputManager.Instance.IsPressed(action);

    public bool IsDown(EAction action) => InputManager.Instance.IsDown(action);

    public bool IsReleased(EAction action) => InputManager.Instance.IsReleased(action);

    public void StartRebind(EAction action, int bindingIndex, Action onComplete = null)
        => InputManager.Instance.StartRebind(action, bindingIndex, onComplete);

    public string GetBindingDisplayString(EAction action, int bindingIndex = 0)
        => InputManager.Instance.GetBindingDisplayString(action, bindingIndex);
}