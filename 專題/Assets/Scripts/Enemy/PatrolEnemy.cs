using UnityEngine;

/// <summary>
/// 定點巡邏：以起點為中心往兩邊巡邏，到端點停下播待機，停留數秒再往回。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PatrolEnemy : MonoBehaviour
{
    [Header("巡邏範圍（相對起點，往兩邊各這麼遠）")]
    [Tooltip("從起點往左右各走這麼遠")]
    [SerializeField] float patrolDistance = 3f;
    [SerializeField] float moveSpeed = 2f;

    [Header("端點停留")]
    [SerializeField] float waitTimeMin = 3f;
    [SerializeField] float waitTimeMax = 5f;

    [Header("朝向")]
    [SerializeField] bool spriteFacesLeft = false;

    Rigidbody2D rb;
    Animator animator;
    EnemyHealth health;

    Vector2 patrolOrigin;
    float rightX, leftX;
    int dir = 1;
    float waitTimer;
    bool isWaiting;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<EnemyHealth>();

        patrolOrigin = transform.position;
        rightX = patrolOrigin.x + patrolDistance;
        leftX = patrolOrigin.x - patrolDistance;
    }

    void Update()
    {
        if (health != null && health.IsDead) return;

        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            SetWalking(false);

            if (waitTimer <= 0)
            {
                isWaiting = false;
                dir *= -1;
            }
            return;
        }

        rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
        SetWalking(true);
        UpdateFacing();

        if (dir > 0 && transform.position.x >= rightX)
            StartWait();
        else if (dir < 0 && transform.position.x <= leftX)
            StartWait();
    }

    void StartWait()
    {
        isWaiting = true;
        waitTimer = Random.Range(waitTimeMin, waitTimeMax);
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    void SetWalking(bool walking)
    {
        if (animator != null)
            animator.SetBool("IsWalking", walking);
    }

    void UpdateFacing()
    {
        float scaleX = Mathf.Abs(transform.localScale.x);
        int visualDir = spriteFacesLeft ? -dir : dir;
        transform.localScale = new Vector3(scaleX * visualDir, transform.localScale.y, transform.localScale.z);
    }

    void OnDrawGizmosSelected()
    {
        // 巡邏範圍（相對起點，編輯時用當前位置預覽）
        Vector3 origin = Application.isPlaying ? (Vector3)patrolOrigin : transform.position;
        Vector3 l = origin + Vector3.left * patrolDistance;
        Vector3 r = origin + Vector3.right * patrolDistance;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(l, r);
        Gizmos.DrawWireSphere(l, 0.3f);
        Gizmos.DrawWireSphere(r, 0.3f);
    }
}