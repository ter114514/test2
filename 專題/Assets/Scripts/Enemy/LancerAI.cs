using UnityEngine;
using System.Collections;

/// <summary>
/// 長槍兵 AI：定點巡邏（端點待機）→ 發現玩家追蹤 → 接近突刺攻擊 → 失去回巡邏。
/// 配合 EnemyHealth、BloodSplatterSpawner、EnemySlowCheck（血晶體緩速）等。
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
public class LancerAI : MonoBehaviour
{
    enum State { Patrol, Waiting, Chase, Attack }

    [Header("巡邏（相對起點）")]
    [SerializeField] float patrolDistance = 5f;
    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float waitTimeMin = 3f;
    [SerializeField] float waitTimeMax = 5f;

    [Header("偵測與追蹤")]
    [SerializeField] float detectRange = 7f;
    [SerializeField] float attackRange = 2f;
    [SerializeField] float loseRange = 9f;
    [SerializeField] float chaseSpeed = 3.5f;

    [Header("攻擊")]
    [SerializeField] float attackCooldown = 1.5f;
    [SerializeField] float attackDuration = 1f;

    [Header("前方地面偵測（不走出平台）")]
    [SerializeField] Transform edgeCheck;
    [SerializeField] float edgeCheckDist = 1f;
    [SerializeField] LayerMask groundLayer;

    [Header("朝向")]
    [SerializeField] bool spriteFacesLeft = false;

    State state = State.Patrol;
    Rigidbody2D rb;
    EnemyHealth health;
    Animator animator;
    Transform player;
    EnemySlowCheck slowCheck;   // 血晶體緩速

    Vector2 patrolOrigin;
    float rightX, leftX;
    int patrolDir = 1;
    float waitTimer;
    float attackTimer;
    bool isAttacking;
    int facingDir = 1;

    // 緩速倍率（沒有 EnemySlowCheck 就是 1）
    float SlowMult => slowCheck != null ? slowCheck.SlowMultiplier : 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<EnemyHealth>();
        animator = GetComponentInChildren<Animator>();
        slowCheck = GetComponent<EnemySlowCheck>();

        patrolOrigin = transform.position;
        rightX = patrolOrigin.x + patrolDistance;
        leftX = patrolOrigin.x - patrolDistance;
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (health != null && health.IsDead) return;

        if (attackTimer > 0) attackTimer -= Time.deltaTime;
        if (isAttacking) return;

        UpdateState();
        RunState();
        UpdateAnimator();
    }

    void UpdateState()
    {
        float dist = player != null
            ? Vector2.Distance(transform.position, player.position)
            : float.MaxValue;

        switch (state)
        {
            case State.Patrol:
            case State.Waiting:
                if (dist <= detectRange) state = State.Chase;
                break;
            case State.Chase:
                if (dist > loseRange) state = State.Patrol;
                else if (dist <= attackRange) state = State.Attack;
                break;
            case State.Attack:
                if (dist > attackRange) state = State.Chase;
                break;
        }
    }

    void RunState()
    {
        switch (state)
        {
            case State.Patrol: Patrol(); break;
            case State.Waiting: Wait(); break;
            case State.Chase: Chase(); break;
            case State.Attack: Attack(); break;
        }
    }

    void Patrol()
    {
        bool reachedEdge = (patrolDir > 0 && transform.position.x >= rightX)
                        || (patrolDir < 0 && transform.position.x <= leftX);

        if (reachedEdge || !HasGroundAhead())
        {
            state = State.Waiting;
            waitTimer = Random.Range(waitTimeMin, waitTimeMax);
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        facingDir = patrolDir;
        rb.linearVelocity = new Vector2(patrolDir * patrolSpeed * SlowMult, rb.linearVelocity.y);
    }

    void Wait()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0)
        {
            patrolDir *= -1;
            state = State.Patrol;
        }
    }

    void Chase()
    {
        if (player == null) return;

        float dir = Mathf.Sign(player.position.x - transform.position.x);
        facingDir = (int)dir;

        if (HasGroundAhead())
            rb.linearVelocity = new Vector2(dir * chaseSpeed * SlowMult, rb.linearVelocity.y);
        else
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    void Attack()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        if (player != null)
            facingDir = (int)Mathf.Sign(player.position.x - transform.position.x);

        if (attackTimer <= 0)
            StartCoroutine(AttackRoutine());
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        if (animator != null) animator.SetTrigger("Attack");

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    bool HasGroundAhead()
    {
        if (edgeCheck == null) return true;
        RaycastHit2D hit = Physics2D.Raycast(edgeCheck.position, Vector2.down, edgeCheckDist, groundLayer);
        return hit.collider != null;
    }

    void UpdateAnimator()
    {
        float scaleX = Mathf.Abs(transform.localScale.x);
        int visualDir = spriteFacesLeft ? -facingDir : facingDir;
        transform.localScale = new Vector3(scaleX * visualDir, transform.localScale.y, transform.localScale.z);

        if (animator != null)
        {
            bool walking = Mathf.Abs(rb.linearVelocity.x) > 0.1f;
            animator.SetBool("IsWalking", walking);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, loseRange);

        Vector3 origin = Application.isPlaying ? (Vector3)patrolOrigin : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);

        if (edgeCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(edgeCheck.position, edgeCheck.position + Vector3.down * edgeCheckDist);
        }
    }
}