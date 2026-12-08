
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float jumpHeight = 1.5f;

    private CharacterController controller;
    private Transform playerCamera;
    private float xRotation;
    private float verticalVelocity;

    private void Start()
    {
        controller = GetComponent<CharacterController>();

        Camera cam = GetComponentInChildren<Camera>();
        if (cam != null)
            playerCamera = cam.transform;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Mouse.current != null && playerCamera != null)
        {
            Vector2 mouse = Mouse.current.delta.ReadValue();

            xRotation -= mouse.y * mouseSensitivity;
            xRotation = Mathf.Clamp(xRotation, -85f, 85f);

            playerCamera.localRotation =
                Quaternion.Euler(xRotation, 0f, 0f);

            transform.Rotate(
                Vector3.up * mouse.x * mouseSensitivity
            );
        }

        float x = 0f;
        float z = 0f;

        if (Keyboard.current.aKey.isPressed) x--;
        if (Keyboard.current.dKey.isPressed) x++;
        if (Keyboard.current.wKey.isPressed) z++;
        if (Keyboard.current.sKey.isPressed) z--;

        Vector3 movement =
            transform.right * x + transform.forward * z;

        controller.Move(
            movement.normalized * moveSpeed * Time.deltaTime
        );


        if (Keyboard.current.spaceKey.wasPressedThisFrame && IsGrounded())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }


        verticalVelocity += gravity * Time.deltaTime;

        controller.Move(
            Vector3.up * verticalVelocity * Time.deltaTime
        );
    }

    private bool IsGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;

        return Physics.SphereCast(
            origin,
            0.3f,
            Vector3.down,
            out RaycastHit hit,
            1.2f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

}
