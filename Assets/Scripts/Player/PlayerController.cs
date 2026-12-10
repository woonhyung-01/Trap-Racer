using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [Header("이동 및 점프")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("숙이기(웅크리기)")]
    [SerializeField] private float crouchMoveMultiplier = 0.55f;
    [SerializeField] private float crouchColliderHeight = 1.0f;
    [SerializeField] private float crouchVisualScaleY = 0.5f;

    [Header("판정 및 비주얼")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Transform ceilingCheck;
    [SerializeField] private float checkRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform visualRoot;

    [Header("플레이어 식별")]
    [SerializeField] private int playerId = 0;
    public int PlayerId => playerId;

    private Rigidbody2D rb;
    private CapsuleCollider2D col;
    private PlayerInput playerInput;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction crouchAction;

    private Vector2 moveInput;
    private bool crouchHeld;
    private bool isGrounded;
    private bool isCrouching;
    private bool canControl = true;
    private float coyoteCounter;
    private float jumpBufferCounter;

    private float standingColliderHeight;
    private Vector2 defaultColliderOffset;
    private Vector3 defaultVisualScale;
    private Vector3 defaultVisualLocalPos;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        playerInput = GetComponent<PlayerInput>();

        standingColliderHeight = col.size.y;
        defaultColliderOffset = col.offset;

        if (visualRoot != null)
        {
            defaultVisualScale = visualRoot.localScale;
            defaultVisualLocalPos = visualRoot.localPosition;
        }

        CacheInputActions();
    }

    private void OnEnable()
    {
        if (playerInput != null && playerInput.actions != null)
        {
            playerInput.actions.FindActionMap("Player", true)?.Enable();
        }
    }

    private void OnDisable()
    {
        if (playerInput != null && playerInput.actions != null)
        {
            playerInput.actions.FindActionMap("Player", true)?.Disable();
        }
    }

    private void Update()
    {
        if (!canControl)
        {
            ResetMovementState();
            return;
        }

        ReadInput();
        UpdateTimers();
        UpdateGroundState();
        UpdateCrouchState();
        TryExecuteJump();
    }

    private void FixedUpdate()
    {
        if (!canControl)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        ApplyHorizontalMovement();
    }

    public void SetControlEnabled(bool enabled)
    {
        canControl = enabled;
        if (!canControl)
        {
            ResetMovementState();
        }
    }

    public void RespawnAt(Vector3 position)
    {
        gameObject.SetActive(true);
        transform.position = position;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        ResetMovementState();
    }

    private void CacheInputActions()
    {
        if (playerInput == null || playerInput.actions == null) return;

        InputActionMap playerMap = playerInput.actions.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
        jumpAction = playerMap.FindAction("Jump", true);
        crouchAction = playerMap.FindAction("Crouch", true);
    }

    private void ReadInput()
    {
        moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        crouchHeld = crouchAction != null && crouchAction.IsPressed();

        if (jumpAction != null && jumpAction.WasPressedThisFrame())
        {
            jumpBufferCounter = jumpBufferTime;
        }
    }

    private void ResetMovementState()
    {
        moveInput = Vector2.zero;
        crouchHeld = false;
        jumpBufferCounter = 0f;
        ApplyCrouchState(false);
    }

    private void UpdateTimers()
    {
        coyoteCounter = isGrounded ? coyoteTime : Mathf.Max(0f, coyoteCounter - Time.deltaTime);
        jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter - Time.deltaTime);
    }

    private void UpdateGroundState()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
    }

    private void UpdateCrouchState()
    {
        bool hasCeiling = HasCeilingAbove();
        bool wantCrouch = crouchHeld || (!crouchHeld && isCrouching && hasCeiling);
        ApplyCrouchState(wantCrouch);
    }

    private bool HasCeilingAbove()
    {
        if (ceilingCheck == null)
        {
            return false;
        }

        return Physics2D.OverlapCircle(ceilingCheck.position, checkRadius, groundLayer);
    }

    private void ApplyCrouchState(bool targetCrouch)
    {
        if (isCrouching == targetCrouch)
        {
            return;
        }

        isCrouching = targetCrouch;
        float heightDiff = standingColliderHeight - crouchColliderHeight;

        if (col != null)
        {
            col.size = new Vector2(col.size.x, isCrouching ? crouchColliderHeight : standingColliderHeight);
            col.offset = isCrouching
                ? new Vector2(defaultColliderOffset.x, defaultColliderOffset.y - heightDiff * 0.5f)
                : defaultColliderOffset;
        }

        if (visualRoot != null)
        {
            float targetY = isCrouching ? defaultVisualScale.y * crouchVisualScaleY : defaultVisualScale.y;
            visualRoot.localScale = new Vector3(defaultVisualScale.x, targetY, defaultVisualScale.z);
            visualRoot.localPosition = isCrouching
                ? new Vector3(defaultVisualLocalPos.x, defaultVisualLocalPos.y - heightDiff * 0.5f, defaultVisualLocalPos.z)
                : defaultVisualLocalPos;
        }
    }

    private void TryExecuteJump()
    {
        if (jumpBufferCounter <= 0f || coyoteCounter <= 0f || HasCeilingAbove())
        {
            return;
        }

        ApplyCrouchState(false);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
    }

    private void ApplyHorizontalMovement()
    {
        float speedMultiplier = isCrouching ? crouchMoveMultiplier : 1f;
        float targetX = moveInput.x * moveSpeed * speedMultiplier;
        rb.linearVelocity = new Vector2(targetX, rb.linearVelocity.y);

        if (visualRoot != null && Mathf.Abs(moveInput.x) > 0.01f)
        {
            float sign = Mathf.Sign(moveInput.x);
            visualRoot.localScale = new Vector3(Mathf.Abs(defaultVisualScale.x) * sign, visualRoot.localScale.y, defaultVisualScale.z);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (groundCheck != null)
        {
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }

        Gizmos.color = Color.yellow;
        if (ceilingCheck != null)
        {
            Gizmos.DrawWireSphere(ceilingCheck.position, checkRadius);
        }
    }
}