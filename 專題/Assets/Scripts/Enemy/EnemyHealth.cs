using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 敵人生命系統。受擊閃紅+擊退，死亡播動畫、停留後淡出消失。
/// 公開血量、擊退、血量事件供回饋/血濺等效果使用。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("生命")]
    [SerializeField] float maxHealth = 50f;

    [Header("受擊")]
    [SerializeField] float flashDuration = 0.1f;
    [SerializeField] Color flashColor = Color.red;

    [Header("死亡")]
    [Tooltip("死亡動畫播完後停最後一幀幾秒")]
    [SerializeField] float holdBeforeFade = 3f;
    [Tooltip("淡出時間")]
    [SerializeField] float fadeDuration = 1.5f;

    [Header("識別")]
    [SerializeField] string enemyId;

    // ---- 事件 ----
    public event Action OnDeath;
    /// <summary>血量變化：(當前, 最大)</summary>
    public event Action<float, float> OnHealthChanged;

    // ---- 公開 ----
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    /// <summary>最後一次受擊的擊退向量（血濺等效果用）</summary>
    public Vector2 LastKnockback { get; private set; }
    public bool IsDead => isDead;

    float currentHealth;
    bool isDead;

    Rigidbody2D rb;
    Collider2D col;
    SpriteRenderer sr;
    Animator animator;
    Color originalColor;
    float flashTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        if (sr != null) originalColor = sr.color;
        currentHealth = maxHealth;
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(enemyId) && DefeatedEnemyTracker.IsDefeated(enemyId))
            Destroy(gameObject);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    void Update()
    {
        if (flashTimer > 0)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0 && sr != null)
                sr.color = originalColor;
        }
    }

    public void TakeDamage(float damage, Vector2 knockback)
    {
        if (isDead) return;

        LastKnockback = knockback;

        currentHealth -= damage;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (sr != null)
        {
            sr.color = flashColor;
            flashTimer = flashDuration;
        }

        if (rb != null && currentHealth > 0)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(knockback, ForceMode2D.Impulse);
        }

        if (currentHealth <= 0)
            Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (!string.IsNullOrEmpty(enemyId))
            DefeatedEnemyTracker.MarkDefeated(enemyId);

        OnDeath?.Invoke();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (col != null) col.enabled = false;

        if (TryGetComponent<PatrolEnemy>(out var patrol)) patrol.enabled = false;
        if (TryGetComponent<EnemyAttacker>(out var attacker)) attacker.enabled = false;

        if (animator != null) animator.SetBool("IsDead", true);

        StartCoroutine(DeathFadeRoutine());
    }

    IEnumerator DeathFadeRoutine()
    {
        yield return new WaitForSeconds(holdBeforeFade);

        if (sr != null)
        {
            float elapsed = 0f;
            Color c = sr.color;
            while (elapsed < fadeDuration)
            {
                c.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                sr.color = c;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        Destroy(gameObject);
    }
}