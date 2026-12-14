using UnityEngine;

/// <summary>
/// 敵人緩速檢查。每幀偵測周圍血晶體，在範圍內減速。
/// 敵人 AI 移動時乘 SlowMultiplier。
/// </summary>
public class EnemySlowCheck : MonoBehaviour
{
    [Header("是否 Boss")]
    [SerializeField] bool isBoss = false;

    [Header("緩速倍率")]
    [Tooltip("一般敵人在晶體範圍內的移速倍率")]
    [SerializeField] float normalSlowMultiplier = 0.5f;
    [Tooltip("Boss 的移速倍率")]
    [SerializeField] float bossSlowMultiplier = 0.75f;

    // 敵人 AI 讀這個（移動時乘）
    public float SlowMultiplier { get; private set; } = 1f;

    void Update()
    {
        bool inSlowZone = IsInAnyCrystalRange();

        if (inSlowZone)
            SlowMultiplier = isBoss ? bossSlowMultiplier : normalSlowMultiplier;
        else
            SlowMultiplier = 1f;
        // 多晶體重疊不疊加（只設一次，不累乘）
    }

    bool IsInAnyCrystalRange()
    {
        var crystals = BloodCrystal.ActiveCrystals;
        for (int i = 0; i < crystals.Count; i++)
        {
            var crystal = crystals[i];
            if (crystal == null) continue;
            float dist = Vector2.Distance(transform.position, crystal.transform.position);
            if (dist <= crystal.SlowRange)
                return true;
        }
        return false;
    }
}