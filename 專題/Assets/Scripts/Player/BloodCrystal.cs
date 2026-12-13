using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 血晶體。生成播形成動畫，存在 10 秒破裂。周圍緩速。
/// 引爆時播爆炸動畫 + 傷害周圍敵人。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BloodCrystal : MonoBehaviour
{
    [Header("存在時間")]
    [SerializeField] float lifetime = 10f;
    [SerializeField] float fadeTime = 1f;

    [Header("緩速")]
    [SerializeField] float slowRange = 2f;
    public float SlowRange => slowRange;

    [Header("爆炸（引爆用）")]
    [Tooltip("爆炸傷害")]
    [SerializeField] float explodeDamage = 15f;
    [Tooltip("爆炸範圍")]
    [SerializeField] float explodeRadius = 2f;
    [SerializeField] float explodeKnockback = 6f;
    [SerializeField] LayerMask enemyLayer;
    [Tooltip("爆炸動畫長度（播完消失）")]
    [SerializeField] float explodeAnimTime = 0.5f;

    public static readonly List<BloodCrystal> ActiveCrystals = new List<BloodCrystal>();

    Animator animator;
    float timer;
    bool breaking;
    bool exploding;
    SpriteRenderer sr;
    Rigidbody2D rb;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Collider2D>().isTrigger = true;
        if (rb != null) rb.gravityScale = 0f;
    }

    void OnEnable() { ActiveCrystals.Add(this); }
    void OnDisable() { ActiveCrystals.Remove(this); }

    void Update()
    {
        if (breaking || exploding) return;

        timer += Time.deltaTime;
        if (timer >= lifetime)
            StartCoroutine(BreakRoutine());
    }

    // ---- 引爆：播爆炸動畫 + 傷害 + 消失 ----
    public void Explode()
    {
        if (exploding || breaking) return;
        exploding = true;
        StartCoroutine(ExplodeRoutine());
    }

    IEnumerator ExplodeRoutine()
    {
        // 從緩速清單移除（爆炸中不緩速）
        ActiveCrystals.Remove(this);

        // 播爆炸動畫
        if (animator != null) animator.SetTrigger("Explode");

        // 傷害周圍敵人
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explodeRadius, enemyLayer);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<IDamageable>(out var dmg))
            {
                Vector2 dir = (hit.transform.position - transform.position).normalized;
                dmg.TakeDamage(explodeDamage, dir * explodeKnockback);
            }
        }

        // 等爆炸動畫播完
        yield return new WaitForSeconds(explodeAnimTime);

        Destroy(gameObject);
    }

    // ---- 自然破裂（10 秒到）----
    IEnumerator BreakRoutine()
    {
        breaking = true;
        if (animator != null) animator.SetBool("IsBreaking", true);
        if (rb != null) rb.gravityScale = 1f;

        float elapsed = 0f;
        Color c = sr != null ? sr.color : Color.white;
        while (elapsed < fadeTime)
        {
            if (sr != null)
            {
                c.a = Mathf.Lerp(1f, 0f, elapsed / fadeTime);
                sr.color = c;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0.5f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, slowRange);   // 緩速範圍
        Gizmos.color = new Color(1, 0.3f, 0, 0.5f);
        Gizmos.DrawWireSphere(transform.position, explodeRadius);   // 爆炸範圍
    }
}