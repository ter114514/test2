using UnityEngine;
using System.Collections;

/// <summary>
/// 吸血攻擊：對前方敵人施放，讓敵人噴出血珠。
/// 不時停、不造成傷害、不消耗吸血值。施放期間鎖住移動。
/// </summary>
public class LifeStealSkill : MonoBehaviour, ISkillUISource
{
    [Header("鎖定")]
    [SerializeField] float lockRange = 6f;
    [SerializeField] LayerMask enemyLayer;

    [Header("冷卻")]
    [SerializeField] float cooldown = 5f;

    [Header("動畫")]
    [SerializeField] Animator animator;
    [SerializeField] string animTrigger = "LifeSteal";

    [Header("特效（可選）")]
    [SerializeField] GameObject castEffectPrefab;

    PlayerInputHandler input;
    float cooldownTimer;
    bool isCasting;

    public bool IsCasting => isCasting;   // ★ 公開給 PlayerMovement 讀，施法中鎖移動

    // ---- ISkillUISource（不消耗吸血值，所以一律足夠）----
    public float CooldownProgress => cooldown > 0 ? Mathf.Clamp01(cooldownTimer / cooldown) : 0;
    public bool CanUse => cooldownTimer <= 0;
    public bool HasEnoughBlood => true;

    void Awake()
    {
        input = GetComponent<PlayerInputHandler>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        if (input != null) input.OnSkill3Pressed += TryUse;
    }

    void OnDisable()
    {
        if (input != null) input.OnSkill3Pressed -= TryUse;
    }

    void Update()
    {
        if (cooldownTimer > 0) cooldownTimer -= Time.deltaTime;
    }

    void TryUse()
    {
        if (isCasting) return;
        if (cooldownTimer > 0) return;

        EnemyHealth target = FindTarget();
        if (target == null) return;

        cooldownTimer = cooldown;
        StartCoroutine(SkillRoutine(target));
    }

    EnemyHealth FindTarget()
    {
        int facing = transform.localScale.x >= 0 ? 1 : -1;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, lockRange, enemyLayer);

        EnemyHealth nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            float dx = hit.transform.position.x - transform.position.x;
            if (Mathf.Sign(dx) != facing) continue;
            float dist = Mathf.Abs(dx);
            if (dist > lockRange) continue;

            if (hit.TryGetComponent<EnemyHealth>(out var eh) && !eh.IsDead)
            {
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = eh;
                }
            }
        }
        return nearest;
    }

    IEnumerator SkillRoutine(EnemyHealth target)
    {
        isCasting = true;

        if (animator != null)
            animator.SetTrigger(animTrigger);

        float faceDir = Mathf.Sign(target.transform.position.x - transform.position.x);
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x) * faceDir,
            transform.localScale.y, transform.localScale.z);

        if (castEffectPrefab != null)
            Instantiate(castEffectPrefab, transform.position, Quaternion.identity);

        yield return new WaitForSeconds(0.4f);

        if (target != null)
        {
            var dropper = target.GetComponentInParent<BloodDropper>();
            if (dropper != null)
                dropper.Drop();
        }

        yield return new WaitForSeconds(0.2f);
        isCasting = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, lockRange);
    }
}