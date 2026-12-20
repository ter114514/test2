using UnityEngine;
using System.Collections;

/// <summary>
/// 玩家移動系統。訂閱 PlayerInputHandler 的輸入事件，在 FixedUpdate 以 Rigidbody2D 移動。
/// 內建土狼時間、跳躍緩衝、衝刺。地面偵測圓圈+射線（斜坡）。
/// 按跳在地面即刻鎖離地，避免起跳時閃走路動畫。
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputHandler))]
public class PlayerMovement : MonoBehaviour
{
    [Header("移動")]
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float deceleration = 70f;

    [Header("跳躍")]
    public float jumpForce = 16f;
    public float jumpCutMultiplier = 0.5f;
    public float fallGravityMultiplier = 2f;

    [Header("手感輔助")]
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;

    [Header("衝刺")]
    public float dashForce = 24f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.5f;

    [Header("地面偵測")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    [Tooltip("斜坡用：圓圈沒偵測到時，往下補一條射線")]
    public float groundCheckRayExtra = 0.4f;
    public LayerMask groundLayer;

    [Tooltip("起跳後強制離地的時間（避免閃走路）")]
    public float jumpGroundLock = 0.12f;

    Rigidbody2D rb;
    PlayerInputHandler input;
    PlayerCombatController combat;

    float moveInput;
    bool isGrounded;
    float coyoteCounter;
    float jumpBufferCounter;
    bool jumpHeld;
    int facingDir = 1;

    bool isDashing;
    float dashCooldownTimer;
    float jumpLockTimer;

    public bool IsDashing => isDashing;
    public bool IsGrounded => isGrounded;
    public float MoveInput => moveInput;
    public int FacingDir => facingDir;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputHandler>();
        combat = GetComponent<PlayerCombatController>();
    }

    void OnEnable()
    {
        input.OnMove += SetMove;
        input.OnJumpPressed += OnJumpPressed;
        input.OnJumpReleased += OnJumpReleased;
        input.OnDashPressed += OnDashPressed;
    }

    void OnDisable()
    {
        input.OnMove -= SetMove;
        input.OnJumpPressed -= OnJumpPressed;
        input.OnJumpReleased -= OnJumpReleased;
        input.OnDashPressed -= OnDashPressed;
    }

    void SetMove(float value) => moveInput = value;

    void OnJumpPressed()
    {
        jumpBufferCounter = jumpBufferTime;
        jumpHeld = true;

        // ★ 在地面（或土狼時間內）按跳 → 立刻鎖離地，動畫馬上切跳躍，不閃走路
        if (isGrounded || coyoteCounter > 0)
            jumpLockTimer = jumpGroundLock;
    }

    void OnJumpReleased()
    {
        jumpHeld = false;
        if (rb.linearVelocity.y > 0)
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                rb.linearVelocity.y * jumpCutMultiplier);
    }

    void OnDashPressed()
    {
        if (dashCooldownTimer > 0) return;
        if (isDashing) return;
        if (combat != null && combat.IsInHardState) return;
        StartCoroutine(DashRoutine());
    }

    IEnumerator DashRoutine()
    {
        isDashing = true;
        dashCooldownTimer = dashCooldown;

        float dir = Mathf.Abs(moveInput) > 0.01f ? Mathf.Sign(moveInput) : facingDir;

        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0f;

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            rb.linearVelocity = new Vector2(dir * dashForce, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        rb.gravityScale = originalGravity;
        isDashing = false;
    }

    void Update()
    {
        UpdateTimers();
        UpdateFacing();
    }

    void FixedUpdate()
    {
        CheckGround();

        if (!isDashing)
        {
            HandleHorizontal();
            HandleJump();
            HandleBetterGravity();
        }
    }

    void UpdateTimers()
    {
        if (isGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        jumpBufferCounter -= Time.deltaTime;

        if (dashCooldownTimer > 0)
            dashCooldownTimer -= Time.deltaTime;
    }

    void UpdateFacing()
    {
        if (isDashing) return;
        if (moveInput > 0.01f) facingDir = 1;
        else if (moveInput < -0.01f) facingDir = -1;
        transform.localScale = new Vector3(facingDir, 1, 1);
    }

    void CheckGround()
    {
        // 起跳鎖定期間強制離地（含按跳當下就鎖）
        if (jumpLockTimer > 0)
        {
            jumpLockTimer -= Time.fixedDeltaTime;
            isGrounded = false;
            return;
        }

        bool circle = Physics2D.OverlapCircle(
            groundCheck.position, groundCheckRadius, groundLayer);
        if (circle)
        {
            isGrounded = true;
            return;
        }

        RaycastHit2D hit = Physics2D.Raycast(
            groundCheck.position, Vector2.down,
            groundCheckRadius + groundCheckRayExtra, groundLayer);
        isGrounded = hit.collider != null;
    }

    void HandleHorizontal()
    {
        float targetSpeed = moveInput * moveSpeed;
        float speedDiff = targetSpeed - rb.linearVelocity.x;
        float accelRate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float movement = speedDiff * accelRate;

        rb.AddForce(Vector2.right * movement * Time.fixedDeltaTime, ForceMode2D.Impulse);
    }

    void HandleJump()
    {
        if (jumpBufferCounter > 0 && coyoteCounter > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0;
            coyoteCounter = 0;
            jumpLockTimer = jumpGroundLock;   // 起跳再確保鎖一次
        }
    }

    void HandleBetterGravity()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y
                * (fallGravityMultiplier - 1) * Time.fixedDeltaTime;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(groundCheck.position,
            groundCheck.position + Vector3.down * (groundCheckRadius + groundCheckRayExtra));
    }
}