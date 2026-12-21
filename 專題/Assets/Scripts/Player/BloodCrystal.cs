using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 血晶體。待機漂浮，存在 10 秒破裂。周圍緩速。
/// 引爆時不直接傷害，改噴出三個投射物（CrystalShard），
/// 方向由玩家角色面向決定（只左右），仰角 -45/0/45。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BloodCrystal : MonoBehaviour
{
    [Header("存在時間")]
    [SerializeField] float lifetime = 10f;
    [SerializeField] float fadeTime = 1f;

    [Header("待機漂浮")]
    [SerializeField] float bobAmplitude = 0.15f;
    [SerializeField] float bobFrequency = 2f;

    [Header("緩速")]
    [SerializeField] float slowRange = 2f;
    public float SlowRange => slowRange;

    [Header("引爆噴結晶")]
    [Tooltip("噴出的碎片投射物 Prefab")]
    [SerializeField] GameObject shardPrefab;
    [Tooltip("噴射速度")]
    [SerializeField] float shardSpeed = 10f;
    [Tooltip("三個投射物的仰角（相對水平，正值往上）")]
    [SerializeField] float[] shardAngles = { -45f, 0f, 45f };
    [Tooltip("爆炸動畫長度（播完消失）")]
    [SerializeField] float explodeAnimTime = 0.5f;

    public static readonly List<BloodCrystal> ActiveCrystals = new List<BloodCrystal>();

    Animator animator;
    float timer;
    bool breaking;
    bool exploding;
    SpriteRenderer sr;
    Rigidbody2D rb;
    PlayerMovement playerMove;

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

        var p = GameObject.FindWithTag("Player");
        if (p != null) playerMove = p.GetComponent<PlayerMovement>();
    }

    void OnEnable()
    {
        if (!ActiveCrystals.Contains(this)) ActiveCrystals.Add(this);
        bobCenter = transform.position;
        bobSeed = Random.value * Mathf.PI * 2f;
    }

    void OnDisable() { ActiveCrystals.Remove(this); }

    void Update()
    {
        if (breaking || exploding) return;

        if (bobbing)
        {
            float offsetY = Mathf.Sin(Time.time * bobFrequency + bobSeed) * bobAmplitude;
            transform.position = bobCenter + new Vector3(0f, offsetY, 0f);
        }

        timer += Time.deltaTime;
        if (timer >= lifetime) StartCoroutine(BreakRoutine());
    }

    // ---- 引爆：噴投射物（不直接傷害）----
    public void Explode()
    {
        if (exploding || breaking) return;
        exploding = true;
        bobbing = false;
        ActiveCrystals.Remove(this);
        StartCoroutine(ExplodeRoutine());
    }

    IEnumerator ExplodeRoutine()
    {
        if (animator != null) animator.SetTrigger("Explode");

        SpawnShards();

        yield return new WaitForSeconds(explodeAnimTime);
        Destroy(gameObject);
    }

    void SpawnShards()
    {
        if (shardPrefab == null)
        {
            Debug.LogWarning("[血晶體] shardPrefab 沒填，無法噴結晶");
            return;
        }

        // 方向由玩家角色面向決定（1 右 / -1 左）
        int dir = 1;
        if (playerMove != null)
            dir = playerMove.FacingDir >= 0 ? 1 : -1;

        // 依 shardAngles 噴出，每個角度一個投射物
        foreach (float angleDeg in shardAngles)
        {
            float rad = angleDeg * Mathf.Deg2Rad;

            // 水平分量乘朝向(左右)，垂直分量照仰角
            Vector2 vel = new Vector2(
                Mathf.Cos(rad) * dir,
                Mathf.Sin(rad)
            ) * shardSpeed;

            GameObject go = Instantiate(shardPrefab, transform.position, Quaternion.identity);
            if (go.TryGetComponent<CrystalShard>(out var shard))
                shard.Launch(vel);
            else if (go.TryGetComponent<Rigidbody2D>(out var srb))
                srb.linearVelocity = vel;
        }
    }

    // ---- 自然破裂 ----
    IEnumerator BreakRoutine()
    {
        breaking = true;
        bobbing = false;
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
    }
}