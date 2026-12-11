using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [Header("플레이어 식별")]
    [SerializeField] private int playerId = 0;
    public int PlayerId => playerId;

    [Header("이동 및 점프")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("벽 타기 및 벽 점프")]
    [SerializeField] private float wallSlideSpeed = 2.5f;
    [SerializeField] private Vector2 wallJumpForce = new Vector2(10f, 14f);
    [SerializeField] private float wallJumpLockTime = 0.15f;
    [SerializeField] private float wallCoyoteTime = 0.12f;

    [Header("숙이기(웅크리기)")]
    [SerializeField] private float crouchMoveMultiplier = 0.55f;
    [SerializeField] private float crouchColliderHeight = 1.0f;
    [SerializeField] private float crouchVisualScaleY = 0.5f;

    [Header("판정 및 비주얼")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Transform ceilingCheck;
    [SerializeField] private Transform wallCheckLeft;
    [SerializeField] private Transform wallCheckRight;
    [SerializeField] private float checkRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform visualRoot;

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
    private bool isWallSliding;
    private bool canControl = true;

    private int lastWallDirection; // -1: 왼쪽 벽, 1: 오른쪽 벽
    private float coyoteCounter;
    private float jumpBufferCounter;
    private float wallCoyoteCounter;
    private float wallJumpLockCounter;

    private float standingColliderHeight;
    private Vector2 defaultColliderOffset;
    private Vector3 defaultVisualScale;
    private Vector3 defaultVisualLocalPos;
    public bool IsCrouching => isCrouching;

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
        UpdateWallState();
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
        ApplyWallSlideVelocity();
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
        isWallSliding = false;
        jumpBufferCounter = 0f;
        wallCoyoteCounter = 0f;
        wallJumpLockCounter = 0f;
        ApplyCrouchState(false);
    }

    private void UpdateTimers()
    {
        coyoteCounter = isGrounded ? coyoteTime : Mathf.Max(0f, coyoteCounter - Time.deltaTime);
        jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter - Time.deltaTime);
        wallCoyoteCounter = Mathf.Max(0f, wallCoyoteCounter - Time.deltaTime);
        wallJumpLockCounter = Mathf.Max(0f, wallJumpLockCounter - Time.deltaTime);
    }

    private void UpdateGroundState()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
        if (isGrounded)
        {
            isWallSliding = false;
            wallCoyoteCounter = 0f;
        }
    }

    private void UpdateWallState()
    {
        if (isGrounded || isCrouching)
        {
            isWallSliding = false;
            return;
        }

        bool touchLeft = wallCheckLeft != null && Physics2D.OverlapCircle(wallCheckLeft.position, checkRadius, groundLayer);
        bool touchRight = wallCheckRight != null && Physics2D.OverlapCircle(wallCheckRight.position, checkRadius, groundLayer);

        if (touchLeft)
        {
            lastWallDirection = -1;
            wallCoyoteCounter = wallCoyoteTime;
        }
        else if (touchRight)
        {
            lastWallDirection = 1;
            wallCoyoteCounter = wallCoyoteTime;
        }

        bool pushingLeftWall = touchLeft && moveInput.x < -0.1f;
        bool pushingRightWall = touchRight && moveInput.x > 0.1f;

        isWallSliding = (pushingLeftWall || pushingRightWall) && rb.linearVelocity.y < 0f;
    }

    private void UpdateCrouchState()
    {
        if (isWallSliding)
        {
            ApplyCrouchState(false);
            return;
        }

        bool hasCeiling = HasCeilingAbove();
        bool wantCrouch = crouchHeld || (!crouchHeld && isCrouching && hasCeiling);
        ApplyCrouchState(wantCrouch);
    }

    private bool HasCeilingAbove()
    {
        if (ceilingCheck == null) return false;
        return Physics2D.OverlapCircle(ceilingCheck.position, checkRadius, groundLayer);
    }

    private void ApplyCrouchState(bool targetCrouch)
    {
        if (isCrouching == targetCrouch) return;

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
        if (jumpBufferCounter <= 0f) return;

        if (coyoteCounter > 0f && !HasCeilingAbove())
        {
            ExecuteGroundJump();
            return;
        }

        if (isWallSliding || wallCoyoteCounter > 0f)
        {
            ExecuteWallJump();
        }
    }

    private void ExecuteGroundJump()
    {
        ApplyCrouchState(false);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
    }

    private void ExecuteWallJump()
    {
        isWallSliding = false;
        jumpBufferCounter = 0f;
        wallCoyoteCounter = 0f;
        wallJumpLockCounter = wallJumpLockTime;

        float jumpDirX = -lastWallDirection;
        rb.linearVelocity = new Vector2(jumpDirX * wallJumpForce.x, wallJumpForce.y);
        UpdateFacing(jumpDirX);
    }

    private void ApplyHorizontalMovement()
    {
        if (wallJumpLockCounter > 0f) return;

        float speedMultiplier = isCrouching ? crouchMoveMultiplier : 1f;
        float targetX = moveInput.x * moveSpeed * speedMultiplier;
        rb.linearVelocity = new Vector2(targetX, rb.linearVelocity.y);

        if (Mathf.Abs(moveInput.x) > 0.01f)
        {
            UpdateFacing(moveInput.x);
        }
    }

    private void ApplyWallSlideVelocity()
    {
        if (!isWallSliding) return;

        if (rb.linearVelocity.y < -wallSlideSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
        }
    }

    public void ApplyExternalLaunch(Vector2 launchVelocity, float horizontalLockTime = 0.15f)
    {
        if (rb == null) return;

        isWallSliding = false;
        wallJumpLockCounter = Mathf.Max(wallJumpLockCounter, horizontalLockTime);
        rb.linearVelocity = launchVelocity;
    }

    private void UpdateFacing(float horizontalDir)
    {
        if (visualRoot == null) return;

        float sign = Mathf.Sign(horizontalDir);
        visualRoot.localScale = new Vector3(Mathf.Abs(defaultVisualScale.x) * sign, visualRoot.localScale.y, defaultVisualScale.z);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (groundCheck != null) Gizmos.DrawWireSphere(groundCheck.position, checkRadius);

        Gizmos.color = Color.yellow;
        if (ceilingCheck != null) Gizmos.DrawWireSphere(ceilingCheck.position, checkRadius);

        Gizmos.color = Color.cyan;
        if (wallCheckLeft != null) Gizmos.DrawWireSphere(wallCheckLeft.position, checkRadius);
        if (wallCheckRight != null) Gizmos.DrawWireSphere(wallCheckRight.position, checkRadius);
    }
}