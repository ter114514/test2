using UnityEngine;
using System.Collections;

/// <summary>
/// 玩家移動系統。斜坡偵測、起跳鎖離地。
/// 施放吸血技能（LifeStealSkill.IsCasting）時鎖住移動/跳躍/衝刺/面向。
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
    public float groundCheckRayExtra = 0.4f;
    public LayerMask groundLayer;

    [Tooltip("起跳後強制離地的時間（避免閃走路）")]
    public float jumpGroundLock = 0.12f;

    Rigidbody2D rb;
    PlayerInputHandler input;
    PlayerCombatController combat;
    LifeStealSkill lifeSteal;         // ★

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

    // ★ 施放吸血技能中（鎖移動）
    bool IsCasting => lifeSteal != null && lifeSteal.IsCasting;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        input = GetComponent<PlayerInputHandler>();
        combat = GetComponent<PlayerCombatController>();
        lifeSteal = GetComponent<LifeStealSkill>();   // ★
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
        if (IsCasting) return;   // ★ 施法中不能跳

        jumpBufferCounter = jumpBufferTime;
        jumpHeld = true;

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
        if (IsCasting) return;   // ★ 施法中不能衝刺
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
        if (IsCasting) return;   // ★ 施法中不改面向（技能自己面向目標）
        if (moveInput > 0.01f) facingDir = 1;
        else if (moveInput < -0.01f) facingDir = -1;
        transform.localScale = new Vector3(facingDir, 1, 1);
    }

    void CheckGround()
    {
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
        // ★ 施法中鎖住水平移動（保留垂直，才會正常落下）
        if (IsCasting)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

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
            jumpLockTimer = jumpGroundLock;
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