using UnityEngine;

/// <summary>
/// 玩家動畫驅動器。地面判斷與速度直接讀 PlayerMovement，
/// 避免兩套判斷不同步。斜坡用整體速度算走路。
/// </summary>
[RequireComponent(typeof(Animator), typeof(Rigidbody2D))]
public class PlayerAnimator : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");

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
        // ★ 地面判斷直接讀 PlayerMovement（同一套，不打架）
        bool grounded = movement != null && movement.IsGrounded;
        animator.SetBool(IsGroundedHash, grounded);

        float speed;
        if (grounded)
        {
            // 在地面：整體速度（含斜向）→ 斜坡也算走路
            speed = rb.linearVelocity.magnitude;
            if (speed < moveThreshold) speed = 0f;
        }
        else
        {
            // 空中：只看水平
            speed = Mathf.Abs(rb.linearVelocity.x);
        }

        animator.SetFloat(SpeedHash, speed);
        animator.SetFloat(VerticalVelocityHash, rb.linearVelocity.y);
    }
}