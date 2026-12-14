using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 血晶體。生成播形成動畫，待機上下漂浮，存在 10 秒破裂。周圍緩速。
/// 引爆時播爆炸動畫 + 傷害周圍敵人。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BloodCrystal : MonoBehaviour
{
    [Header("存在時間")]
    [SerializeField] float lifetime = 10f;
    [SerializeField] float fadeTime = 1f;

    [Header("待機漂浮")]
    [Tooltip("上下幅度（世界單位）")]
    [SerializeField] float bobAmplitude = 0.15f;
    [Tooltip("漂浮速度")]
    [SerializeField] float bobFrequency = 2f;

    [Header("緩速")]
    [SerializeField] float slowRange = 2f;
    public float SlowRange => slowRange;

    [Header("爆炸（引爆用）")]
    [SerializeField] float explodeDamage = 15f;
    [SerializeField] float explodeRadius = 2f;
    [SerializeField] float explodeKnockback = 6f;
    [SerializeField] LayerMask enemyLayer;
    [SerializeField] float explodeAnimTime = 0.5f;

    public static readonly List<BloodCrystal> ActiveCrystals = new List<BloodCrystal>();

    Animator animator;
    float timer;
    bool breaking;
    bool exploding;
    SpriteRenderer sr;
    Rigidbody2D rb;

    // 漂浮用
    Vector3 bobCenter;
    float bobSeed;
    bool bobbing = true;

    public bool IsActiveForSlow => !exploding && !breaking;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Collider2D>().isTrigger = true;
        if (rb != null) rb.gravityScale = 0f;
    }

    void OnEnable()
    {
        if (!ActiveCrystals.Contains(this)) ActiveCrystals.Add(this);

        // 以生成位置為漂浮中心，隨機相位讓多顆晶體不同步
        bobCenter = transform.position;
        bobSeed = Random.value * Mathf.PI * 2f;
    }

    void OnDisable() { ActiveCrystals.Remove(this); }

    void Update()
    {
        if (breaking || exploding) return;

        // 待機上下漂浮
        if (bobbing)
        {
            float offsetY = Mathf.Sin(Time.time * bobFrequency + bobSeed) * bobAmplitude;
            transform.position = bobCenter + new Vector3(0f, offsetY, 0f);
        }

        timer += Time.deltaTime;
        if (timer >= lifetime) StartCoroutine(BreakRoutine());
    }

    // ---- 引爆 ----
    public void Explode()
    {
        if (exploding || breaking) return;
        exploding = true;
        bobbing = false;   // 停止漂浮

        // 立刻移出緩速清單，爆炸瞬間就停止減速
        ActiveCrystals.Remove(this);

        StartCoroutine(ExplodeRoutine());
    }

    IEnumerator ExplodeRoutine()
    {
        if (animator != null) animator.SetTrigger("Explode");

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explodeRadius, enemyLayer);
        Debug.Log($"[晶體爆炸] enemyLayer 範圍內抓到 {hits.Length} 個 Collider，explodeRadius={explodeRadius}");

        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<IDamageable>(out var dmg))
            {
                Vector2 dir = (hit.transform.position - transform.position).normalized;
                dmg.TakeDamage(explodeDamage, dir * explodeKnockback);
                Debug.Log($"[晶體爆炸] 對 {hit.name} 造成 {explodeDamage} 傷害");
            }
            else
            {
                Debug.Log($"[晶體爆炸] {hit.name} 沒有 IDamageable，沒傷害");
            }
        }

        yield return new WaitForSeconds(explodeAnimTime);
        Destroy(gameObject);
    }

    // ---- 自然破裂 ----
    IEnumerator BreakRoutine()
    {
        breaking = true;
        bobbing = false;   // 停止漂浮
        ActiveCrystals.Remove(this);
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
        Gizmos.DrawWireSphere(transform.position, slowRange);
        Gizmos.color = new Color(1, 0.3f, 0, 0.5f);
        Gizmos.DrawWireSphere(transform.position, explodeRadius);
    }
}