using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputController))]
public class PlayerAiming : NetworkBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Camera _camera;
    [SerializeField] private float rotationSpeed = 20f;
    [SerializeField] private float gamepadDeadzone = 0.1f;

    private PlayerInputController _input;

    public Vector3 AimDirection { get; private set; } = Vector3.forward;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();

        if (_camera == null)
            _camera = Camera.main;
    }

    private void Update()
    {
        if (!IsOwner) return;
        UpdateAim();
    }

    private void UpdateAim()
    {
        Vector3 dir = GetAimDirection();
        if (dir.sqrMagnitude < 0.001f) return;

        AimDirection = dir.normalized;

        if (visual != null)
        {
            Quaternion target = Quaternion.LookRotation(AimDirection);
            visual.rotation = Quaternion.Slerp(
                visual.rotation,
                target,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    private Vector3 GetAimDirection()
    {
        Vector2 rightStick = _input.GetAim();
        if (rightStick.sqrMagnitude > gamepadDeadzone * gamepadDeadzone)
            return new Vector3(rightStick.x, 0f, rightStick.y);

        if (Mouse.current != null && _camera != null)
        {
            Ray ray = _camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane groundPlane = new Plane(Vector3.up, transform.position);

            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 dir = hitPoint - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    return dir;
            }
        }

        return AimDirection;
    }
}
