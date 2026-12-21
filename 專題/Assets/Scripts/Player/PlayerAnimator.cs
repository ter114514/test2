using UnityEngine;

/// <summary>
/// 玩家動畫驅動器。地面判斷與速度直接讀 PlayerMovement。
/// 斜坡用整體速度算走路。衝刺讀 IsDashing。
/// </summary>
[RequireComponent(typeof(Animator), typeof(Rigidbody2D))]
public class PlayerAnimator : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    static readonly int IsDashingHash = Animator.StringToHash("IsDashing");   // ★

    [Tooltip("低於這個速度視為靜止（避免斜坡微滑誤判走路）")]
    public float moveThreshold = 0.5f;

    Animator animator;
    Rigidbody2D rb;
    PlayerMovement movement;

    void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        bool grounded = movement != null && movement.IsGrounded;
        animator.SetBool(IsGroundedHash, grounded);

        // ★ 衝刺狀態
        bool dashing = movement != null && movement.IsDashing;
        animator.SetBool(IsDashingHash, dashing);

        float speed;
        if (grounded)
        {
            speed = rb.linearVelocity.magnitude;
            if (speed < moveThreshold) speed = 0f;
        }
        else
        {
            speed = Mathf.Abs(rb.linearVelocity.x);
        }

        animator.SetFloat(SpeedHash, speed);
        animator.SetFloat(VerticalVelocityHash, rb.linearVelocity.y);
    }
}