using UnityEngine;

/// <summary>
/// 血晶碎片投射物。引爆時噴出，飛行中撞到敵人造成傷害。
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class CrystalShard : MonoBehaviour
{
    [Header("傷害")]
    [SerializeField] float damage = 10f;
    [SerializeField] float knockback = 5f;
    [SerializeField] LayerMask enemyLayer;

    [Header("飛行")]
    [Tooltip("存活時間（秒後自動消失）")]
    [SerializeField] float lifetime = 3f;
    [Tooltip("撞到敵人後是否消失")]
    [SerializeField] bool destroyOnHit = true;

    Rigidbody2D rb;
    bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    // 由 BloodCrystal 發射時呼叫，給初速度
    public void Launch(Vector2 velocity)
    {
        rb.linearVelocity = velocity;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        // 只打敵人層
        if ((enemyLayer.value & (1 << other.gameObject.layer)) == 0) return;

        var dmg = other.GetComponentInParent<IDamageable>();
        if (dmg != null)
        {
            Vector2 dir = rb.linearVelocity.normalized;
            dmg.TakeDamage(damage, dir * knockback);
            hasHit = true;

            if (destroyOnHit) Destroy(gameObject);
        }
    }
}