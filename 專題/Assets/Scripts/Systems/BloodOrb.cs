using UnityEngine;

/// <summary>
/// 血珠。噴出後滯空閃爍 1 秒（可凝結窗口），沒被凝結就飛向主角身體加吸血值。
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class BloodOrb : MonoBehaviour
{
    [Header("吸血值")]
    [SerializeField] float bloodValue = 5f;

    [Header("噴出")]
    [SerializeField] float burstForceMin = 2f;
    [SerializeField] float burstForceMax = 4f;
    [Tooltip("噴出後飛多久進入滯空")]
    [SerializeField] float burstSettleTime = 0.3f;

    [Header("滯空（可凝結窗口）")]
    [SerializeField] float hoverTime = 1f;
    [SerializeField] float blinkInterval = 0.1f;

    [Header("飛向主角")]
    [SerializeField] float flyToPlayerSpeed = 12f;
    [Tooltip("瞄準玩家身體的高度偏移（腳底軸心往上到身體中心）")]
    [SerializeField] float targetYOffset = 0.8f;

    enum State { Bursting, Hovering, FlyingToPlayer, Frozen }
    State state = State.Bursting;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Transform player;
    BloodResource playerBlood;

    float hoverTimer;
    float blinkTimer;
    float settleTimer;

    public bool CanFreeze => state == State.Hovering;
    public float BloodValue => bloodValue;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerBlood = p.GetComponent<BloodResource>();
        }
    }

    /// <summary>由 BloodDropper 呼叫，噴出血珠</summary>
    public void Burst()
    {
        float angle = Random.Range(50f, 130f);
        Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        float force = Random.Range(burstForceMin, burstForceMax);
        rb.linearVelocity = dir * force;

        settleTimer = burstSettleTime;
        hoverTimer = hoverTime;
        state = State.Bursting;
    }

    void Update()
    {
        switch (state)
        {
            case State.Bursting:
                settleTimer -= Time.deltaTime;
                if (settleTimer <= 0)
                {
                    state = State.Hovering;
                    rb.linearVelocity = Vector2.zero;
                    rb.gravityScale = 0f;
                }
                break;

            case State.Hovering:
                Blink();
                hoverTimer -= Time.deltaTime;
                if (hoverTimer <= 0)
                    StartFlyToPlayer();
                break;

            case State.FlyingToPlayer:
                FlyToPlayer();
                break;
        }
    }

    void Blink()
    {
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            blinkTimer = blinkInterval;
        }
    }

    void StartFlyToPlayer()
    {
        state = State.FlyingToPlayer;
        if (sr != null) sr.enabled = true;
    }

    // 玩家身體中心（腳底軸心往上偏移）
    Vector3 PlayerTarget =>
        player.position + Vector3.up * targetYOffset;

    void FlyToPlayer()
    {
        if (player == null) { Destroy(gameObject); return; }

        Vector3 target = PlayerTarget;   // ★ 瞄準身體中心而非腳底

        transform.position = Vector3.MoveTowards(
            transform.position, target, flyToPlayerSpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, target) < 0.5f)
        {
            if (playerBlood != null) playerBlood.Gain(bloodValue);
            Destroy(gameObject);
        }
    }

    /// <summary>給凝結系統呼叫，這顆被凝結（消失，由晶體取代）</summary>
    public void FreezeConsume()
    {
        state = State.Frozen;
        Destroy(gameObject);
    }
}