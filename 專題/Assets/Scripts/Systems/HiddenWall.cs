using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

/// <summary>
/// 隱藏房間。Side：貼牆停留數秒開啟。Down：站在地板上連按兩次下蹲開啟。
/// 玩家離開房間範圍後自動恢復成牆。支援多個 TouchZone（例如牆的左右兩側）。
/// </summary>
public class HiddenWall : MonoBehaviour
{
    public enum Mode { Side, Down }

    [Header("類型")]
    [SerializeField] Mode mode = Mode.Side;

    [Header("偵測範圍（都要勾 Is Trigger）")]
    [Tooltip("觸發區，可放多個（例如牆的左側與右側），碰到任何一個都算")]
    [SerializeField] Collider2D[] touchZones;
    [Tooltip("涵蓋整個隱藏房、通道與所有 TouchZone，玩家離開它才會恢復成牆")]
    [SerializeField] Collider2D roomZone;

    [Header("牆面外觀與碰撞")]
    [SerializeField] Tilemap[] coverTilemaps;
    [SerializeField] SpriteRenderer[] coverSprites;
    [Tooltip("揭開時要關掉的實體碰撞（例如牆 Tilemap 的 Tilemap Collider 2D）")]
    [SerializeField] Collider2D[] solidColliders;
    [SerializeField] float fadeTime = 0.3f;

    [Header("側面牆")]
    [SerializeField] float stayTime = 2f;

    [Header("下方牆")]
    [SerializeField] float doublePressWindow = 0.4f;

    Collider2D playerCol;
    bool revealed;
    float stayTimer;
    float lastPressTime = -99f;
    float alpha = 1f;

    void Update()
    {
        if (touchZones == null || touchZones.Length == 0 || roomZone == null)
        {
            Debug.LogWarning("HiddenWall 欄位未填：" + name, this);
            enabled = false;
            return;
        }

        if (playerCol == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerCol = p.GetComponentInChildren<Collider2D>();
            if (playerCol == null) return;
        }

        if (!revealed) CheckReveal();
        else if (!roomZone.OverlapPoint(playerCol.bounds.center)) Conceal();

        UpdateFade();
    }

    bool IsTouchingAny()
    {
        foreach (var z in touchZones)
            if (z != null && z.IsTouching(playerCol)) return true;
        return false;
    }

    void CheckReveal()
    {
        bool touching = IsTouchingAny();

        if (mode == Mode.Side)
        {
            if (touching)
            {
                stayTimer += Time.deltaTime;
                if (stayTimer >= stayTime) Reveal();
            }
            else stayTimer = 0f;
        }
        else
        {
            if (!touching) return;
            if (!DownPressed()) return;

            if (Time.time - lastPressTime <= doublePressWindow) Reveal();
            else lastPressTime = Time.time;
        }
    }

    // 若你的下蹲鍵不是 S / ↓，改這裡（或改成訂閱 PlayerInputHandler 的事件）
    bool DownPressed()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame);
    }

    void Reveal()
    {
        revealed = true;
        stayTimer = 0f;
        lastPressTime = -99f;
        foreach (var c in solidColliders) if (c != null) c.enabled = false;
    }

    void Conceal()
    {
        revealed = false;
        stayTimer = 0f;
        foreach (var c in solidColliders) if (c != null) c.enabled = true;
    }

    void UpdateFade()
    {
        float target = revealed ? 0f : 1f;
        if (Mathf.Approximately(alpha, target)) return;

        alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / Mathf.Max(0.01f, fadeTime));

        foreach (var t in coverTilemaps)
            if (t != null) { var c = t.color; c.a = alpha; t.color = c; }
        foreach (var s in coverSprites)
            if (s != null) { var c = s.color; c.a = alpha; s.color = c; }
    }
}