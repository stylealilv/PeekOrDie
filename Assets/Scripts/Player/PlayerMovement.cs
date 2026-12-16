
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float crouchSpeed = 1.5f;

    private Rigidbody2D rb;
    private Vector2 movementInput;

    public bool IsRunning { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsMoving { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        // Nhận input di chuyển.
        movementInput.x = Input.GetAxisRaw("Horizontal");
        movementInput.y = Input.GetAxisRaw("Vertical");

        movementInput = movementInput.normalized;

        // Nhấn Ctrl để bật/tắt Crouch.
        if (Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl))
        {
            IsCrouching = !IsCrouching;
        }

        // Kiểm tra di chuyển.
        IsMoving = movementInput.sqrMagnitude > 0f;

        // Giữ Shift: tự động thoát Crouch và chạy nhanh.
        bool isHoldingShift =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        if (isHoldingShift)
        {
            IsCrouching = false;
        }

        IsRunning = isHoldingShift &&
                    !IsCrouching &&
                    IsMoving;
    }

    private void FixedUpdate()
    {
        float currentSpeed;

        if (IsCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (IsRunning)
        {
            currentSpeed = runSpeed;
        }
        else
        {
            currentSpeed = walkSpeed;
        }

        rb.linearVelocity = movementInput * currentSpeed;
    }
}
