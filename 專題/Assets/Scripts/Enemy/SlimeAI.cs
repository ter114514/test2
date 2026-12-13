using UnityEngine;
using System.Collections;

/// <summary>
/// 史萊姆 AI：巡邏滑行 → 發現玩家追蹤 → 接近撲擊（往玩家衝撞傷害）→ 失去回巡邏。
/// 動畫只有 Move（滑行，預設一直播）、Lunge（撲擊）、Death。無 Idle。
/// 配合 EnemyHealth、EnemySlowCheck（血晶體緩速）等。
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
public class SlimeAI : MonoBehaviour
{
    enum State { Patrol, Waiting, Chase, Lunge }

    [Header("巡邏（相對起點）")]
    [SerializeField] float patrolDistance = 4f;
    [SerializeField] float patrolSpeed = 1.5f;
    [SerializeField] float waitTimeMin = 1f;
    [SerializeField] float waitTimeMax = 2f;

    [Header("偵測與追蹤")]
    [SerializeField] float detectRange = 6f;
    [SerializeField] float lungeRange = 2.5f;
    [SerializeField] float loseRange = 8f;
    [SerializeField] float chaseSpeed = 3f;

    [Header("撲擊")]
    [SerializeField] float lungeForce = 10f;
    [SerializeField] float lungeUpForce = 4f;
    [SerializeField] float lungeCooldown = 2f;
    [SerializeField] float lungeDuration = 0.4f;
    [SerializeField] float lungeWindup = 0.2f;

    [Header("撲擊傷害")]
    [SerializeField] float lungeDamage = 1f;
    [SerializeField] float lungeKnockback = 6f;
    [SerializeField] Vector2 hitBoxSize = new Vector2(1f, 1f);
    [SerializeField] float hitBoxReach = 0.5f;
    [SerializeField] LayerMask playerLayer;

    [Header("前方地面偵測")]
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
    EnemySlowCheck slowCheck;

    Vector2 patrolOrigin;
    float rightX, leftX;
    int patrolDir = 1;
    float waitTimer;
    float lungeTimer;
    bool isLunging;
    int facingDir = 1;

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

        if (lungeTimer > 0) lungeTimer -= Time.deltaTime;
        if (isLunging) return;

        UpdateState();
        RunState();
        UpdateFacing();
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
                else if (dist <= lungeRange) state = State.Lunge;
                break;
            case State.Lunge:
                if (dist > lungeRange) state = State.Chase;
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
            case State.Lunge: LungeState(); break;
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

    void LungeState()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        if (player != null)
            facingDir = (int)Mathf.Sign(player.position.x - transform.position.x);

        if (lungeTimer <= 0)
            StartCoroutine(LungeRoutine());
    }

    IEnumerator LungeRoutine()
    {
        isLunging = true;
        lungeTimer = lungeCooldown;

        if (animator != null) animator.SetTrigger("Lunge");

        if (player != null)
            facingDir = (int)Mathf.Sign(player.position.x - transform.position.x);
        UpdateFacing();

        yield return new WaitForSeconds(lungeWindup);

        if (health != null && health.IsDead) { isLunging = false; yield break; }

        rb.linearVelocity = new Vector2(facingDir * lungeForce * SlowMult, lungeUpForce);

        float elapsed = 0f;
        while (elapsed < lungeDuration)
        {
            DoLungeHit();
            elapsed += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        isLunging = false;
    }

    void DoLungeHit()
    {
        Vector2 center = (Vector2)transform.position + Vector2.right * facingDir * hitBoxReach;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitBoxSize, 0, playerLayer);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("Player") && hit.TryGetComponent<IDamageable>(out var dmg))
            {
                Vector2 knockback = new Vector2(facingDir, 0.3f).normalized * lungeKnockback;
                dmg.TakeDamage(lungeDamage, knockback);
            }
        }
    }

    bool HasGroundAhead()
    {
        if (edgeCheck == null) return true;
        RaycastHit2D hit = Physics2D.Raycast(edgeCheck.position, Vector2.down, edgeCheckDist, groundLayer);
        return hit.collider != null;
    }

    void UpdateFacing()
    {
        float scaleX = Mathf.Abs(transform.localScale.x);
        int visualDir = spriteFacesLeft ? -facingDir : facingDir;
        transform.localScale = new Vector3(scaleX * visualDir, transform.localScale.y, transform.localScale.z);
        // 無 IsMoving：動畫只有 Move（預設一直播）、Lunge、Death
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, lungeRange);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, loseRange);

        Vector3 origin = Application.isPlaying ? (Vector3)patrolOrigin : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin + Vector3.left * patrolDistance, origin + Vector3.right * patrolDistance);

        Vector2 hitCenter = (Vector2)transform.position + Vector2.right * facingDir * hitBoxReach;
        Gizmos.color = new Color(1, 0.4f, 0, 0.5f);
        Gizmos.DrawWireCube(hitCenter, hitBoxSize);
    }
}