using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerInputController))]
public class PlayerMovement : NetworkBehaviour
{
    private PlayerInputController _input;
    private Animator _animator;

    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private Transform visual;

    private Vector2 _lastMoveDirection = Vector2.down;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        _animator = GetComponentInChildren<Animator>();
        GetComponent<Renderer>().material.color = Color.red;
    }

    private void Update()
    {
        if (!IsOwner) return;

        HandleMovement();
    }

    private void HandleMovement()
    {
        Vector2 input = _input.GetMove();
        bool isMoving = input.sqrMagnitude > 0.0001f;

        if (isMoving)
        {
            Vector2 moveDirection = input.normalized;
            _lastMoveDirection = moveDirection;

            Vector3 worldDirection = new Vector3(moveDirection.x, 0f, moveDirection.y);

            transform.position += speed * Time.deltaTime * worldDirection;

            RotateVisual(worldDirection);
        }

        UpdateAnimator(isMoving, input);
    }

    private void RotateVisual(Vector3 worldDirection)
    {
        if (visual == null) return;

        Quaternion targetRotation = Quaternion.LookRotation(worldDirection);
        visual.rotation = Quaternion.Slerp(
            visual.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void UpdateAnimator(bool isMoving, Vector2 input)
    {
        if (_animator == null) return;

        _animator.SetBool("IsMoving", isMoving);

        if (isMoving)
        {
            Vector2 moveDirection = input.normalized;
            _animator.SetFloat("x", moveDirection.x);
            _animator.SetFloat("y", moveDirection.y);
        }
        else
        {
            _animator.SetFloat("x", _lastMoveDirection.x);
            _animator.SetFloat("y", _lastMoveDirection.y);
        }
    }
}