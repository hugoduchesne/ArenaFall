using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerInputController))]
public class PlayerMovement : NetworkBehaviour
{
    private PlayerInputController _input;
    [SerializeField] float speed = 5f;

    private void Awake()
    {
        _input = GetComponent<PlayerInputController>();
        GetComponent<Renderer>().material.color = Color.red;
    }

    private void Update()
    {
        if (!IsOwner) return;
        

        if (_input.IsPressed(EAction.Move))
        {
            Vector2 moveInput = _input.GetMove();
            Vector3 direction = new Vector3(moveInput.x, 0, moveInput.y).normalized;
            transform.position += speed * Time.deltaTime * direction;
        }
        
    }
}