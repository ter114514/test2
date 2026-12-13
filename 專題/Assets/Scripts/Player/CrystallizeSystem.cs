using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 血液凝結系統。
/// 單按右鍵（BT≥20）：3 格內滯空血珠凝結成血晶體（3 珠→1 晶，最多 5 顆）。
/// 雙按右鍵（BT≥10）：3 格內血晶體自己爆炸（播爆炸動畫 + 傷害周圍敵人）。
/// 施法/引爆都不鎖玩家行動。
/// </summary>
public class CrystallizeSystem : MonoBehaviour
{
    [Header("參考")]
    [SerializeField] PlayerInputHandler input;
    [SerializeField] BloodResource blood;
    [SerializeField] GameObject crystalPrefab;
    [SerializeField] AudioSource audioSource;

    [Header("凝結（單按）")]
    [SerializeField] float crystallizeCost = 20f;
    [SerializeField] float crystallizeRange = 3f;
    [SerializeField] int orbsPerCrystal = 3;
    [SerializeField] int maxCrystals = 5;
    [SerializeField] LayerMask orbLayer;
    [SerializeField] AudioClip crystallizeSound;

    [Header("引爆（雙按）")]
    [SerializeField] float detonateCost = 10f;
    [SerializeField] float detonateRange = 3f;
    [SerializeField] AudioClip detonateSound;

    [Header("單/雙按判定")]
    [SerializeField] float doubleClickTime = 0.3f;

    readonly List<BloodCrystal> activeCrystals = new List<BloodCrystal>();

    float lastClickTime = -999f;
    bool pendingSingle = false;

    void Awake()
    {
        if (input == null) input = GetComponent<PlayerInputHandler>();
        if (blood == null) blood = GetComponent<BloodResource>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        if (input != null)
        {
            input.OnCrystallizePressed += HandleRightClick;
            Debug.Log("[凝結] 已訂閱 OnCrystallizePressed，input = " + input.name);
        }
        else
        {
            Debug.LogError("[凝結] input 是 null！沒訂閱");
        }
    }

    void OnDisable()
    {
        if (input != null) input.OnCrystallizePressed -= HandleRightClick;
    }

    void Update()
    {
        if (pendingSingle && Time.time - lastClickTime > doubleClickTime)
        {
            pendingSingle = false;
            TryCrystallize();
        }
    }

    void HandleRightClick()
    {
        if (Time.time - lastClickTime <= doubleClickTime)
        {
            // 雙按 → 引爆
            pendingSingle = false;
            lastClickTime = Time.time;
            Debug.Log("[引爆] 判定為雙按，呼叫 TryDetonate");
            TryDetonate();
        }
        else
        {
            // 第一下 → 掛起等 Update 判定單按
            pendingSingle = true;
            lastClickTime = Time.time;
        }
    }

    // ---- 單按：凝結 ----
    void TryCrystallize()
    {
        if (blood == null || blood.CurrentBlood < crystallizeCost) return;

        activeCrystals.RemoveAll(c => c == null);
        if (activeCrystals.Count >= maxCrystals) return;

        List<BloodOrb> hovering = FindHoveringOrbs();
        if (hovering.Count < orbsPerCrystal) return;

        int convertible = hovering.Count / orbsPerCrystal;
        int roomLeft = maxCrystals - activeCrystals.Count;
        int makeCount = Mathf.Min(convertible, roomLeft);
        if (makeCount <= 0) return;

        blood.TryConsume(crystallizeCost);

        if (crystallizeSound != null && audioSource != null)
            audioSource.PlayOneShot(crystallizeSound);

        int orbIndex = 0;
        for (int i = 0; i < makeCount; i++)
        {
            Vector3 center = Vector3.zero;
            for (int j = 0; j < orbsPerCrystal; j++)
            {
                BloodOrb orb = hovering[orbIndex++];
                center += orb.transform.position;
                orb.FreezeConsume();
            }
            center /= orbsPerCrystal;
            SpawnCrystal(center);
        }
    }

    void SpawnCrystal(Vector3 pos)
    {
        if (crystalPrefab == null)
        {
            Debug.LogWarning("[凝結] crystalPrefab 沒填，無法生成晶體");
            return;
        }
        GameObject go = Instantiate(crystalPrefab, pos, Quaternion.identity);
        if (go.TryGetComponent<BloodCrystal>(out var crystal))
        {
            activeCrystals.Add(crystal);
            Debug.Log($"[凝結] 生成晶體，目前場上晶體={activeCrystals.Count}");
        }
        else
        {
            Debug.LogWarning("[凝結] 生成的 Prefab 沒有 BloodCrystal 元件");
        }
    }

    List<BloodOrb> FindHoveringOrbs()
    {
        var result = new List<BloodOrb>();
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, crystallizeRange, orbLayer);
        foreach (var col in cols)
        {
            if (col.TryGetComponent<BloodOrb>(out var orb) && orb.CanFreeze)
                result.Add(orb);
        }

        Debug.Log($"[凝結] 範圍內血珠總數={cols.Length}，可凝結(滯空)={result.Count}");

        result.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
            .CompareTo(Vector2.Distance(transform.position, b.transform.position)));
        return result;
    }

    // ---- 雙按：引爆 ----
    void TryDetonate()
    {
        Debug.Log($"[引爆] 進入 TryDetonate，血量={(blood == null ? -1 : blood.CurrentBlood)}，需要={detonateCost}，場上晶體={activeCrystals.Count}");

        if (blood == null || blood.CurrentBlood < detonateCost)
        {
            Debug.Log("[引爆] 血量不足或 blood=null，中止");
            return;
        }

        activeCrystals.RemoveAll(c => c == null);

        var toDetonate = new List<BloodCrystal>();
        foreach (var c in activeCrystals)
        {
            if (c == null) continue;
            float dist = Vector2.Distance(transform.position, c.transform.position);
            Debug.Log($"[引爆] 晶體距離={dist:F2}，引爆範圍={detonateRange}");
            if (dist <= detonateRange)
                toDetonate.Add(c);
        }

        Debug.Log($"[引爆] 範圍內可引爆晶體={toDetonate.Count}");

        if (toDetonate.Count == 0)
        {
            Debug.Log("[引爆] 範圍內沒晶體，中止");
            return;
        }

        blood.TryConsume(detonateCost);

        if (detonateSound != null && audioSource != null)
            audioSource.PlayOneShot(detonateSound);

        foreach (var crystal in toDetonate)
        {
            activeCrystals.Remove(crystal);
            Debug.Log("[引爆] 呼叫 crystal.Explode()");
            crystal.Explode();
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.2f, 0.8f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, crystallizeRange);
        Gizmos.color = new Color(1f, 0.3f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, detonateRange);
    }
}