using UnityEngine;

/// <summary>
/// 血珠掉落器。掛在敵人身上，吸血攻擊時噴出指定數量的血珠。
/// 不同敵人設不同 orbCount（長槍兵 15、史萊姆 5）。
/// </summary>
public class BloodDropper : MonoBehaviour
{
    [Header("血珠")]
    [SerializeField] BloodOrb orbPrefab;
    [Tooltip("這個敵人噴出的血珠數量（長槍兵 15、史萊姆 5）")]
    [SerializeField] int orbCount = 5;

    [Header("噴出")]
    [Tooltip("血珠左右散開的範圍")]
    [SerializeField] float spreadRange = 2f;
    [SerializeField] float spawnHeightOffset = 0.3f;

    [Header("特效（可選）")]
    [SerializeField] GameObject spraySprefab;   // 拖入 BloodSpray

    /// <summary>吸血攻擊命中時呼叫這個。</summary>
    public void Drop()
    {
        if (orbPrefab == null) return;

        Vector2 from = (Vector2)transform.position + Vector2.up * spawnHeightOffset;

        if (spraySprefab != null)
            Instantiate(spraySprefab, from, Quaternion.identity);

        for (int i = 0; i < orbCount; i++)
        {
            var orb = Instantiate(orbPrefab, from, Quaternion.identity);
            orb.Burst();   // 噴出 → 滯空閃爍 → 飛向主角或被凝結
        }
    }
}