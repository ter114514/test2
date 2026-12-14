using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 鐵門。玩家在左側按 E → 門板往右展開（用 framesFromLeft）；
/// 在右側按 E → 門板往左展開（用 framesFromRight）。離開範圍自動關門。
/// 兩組 Frames 都是：第 0 張＝細柱(全開)，最後一張＝完整的門(全關)。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class IronGate : MonoBehaviour
{
    [Header("玩家在門左側開門（門板往右展開）→ Door_RIGHT 的 5 格")]
    [SerializeField] Sprite[] framesFromLeft;
    [Header("玩家在門右側開門（門板往左展開）→ Door_LEFT 的 5 格")]
    [SerializeField] Sprite[] framesFromRight;

    [SerializeField] float frameRate = 10f;
    [Tooltip("勾選＝第 0 張是全關，最後一張是全開。新圖不用勾")]
    [SerializeField] bool firstFrameIsClosed = false;

    [Header("碰撞")]
    [SerializeField] Collider2D solidCollider;
    [SerializeField] Collider2D interactZone;

    [Header("提示（可選）")]
    [SerializeField] GameObject promptUI;

    [Header("音效（可選）")]
    [SerializeField] AudioClip openSound;
    [SerializeField] AudioClip closeSound;
    [Range(0f, 1f)][SerializeField] float soundVolume = 0.8f;

    SpriteRenderer sr;
    Collider2D playerCol;
    Sprite[] current;          // 目前使用的那一組
    float frameIndex;
    bool wantOpen;

    float ClosedFrame => firstFrameIsClosed ? 0f : current.Length - 1;
    float OpenFrame => firstFrameIsClosed ? current.Length - 1 : 0f;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (promptUI != null) promptUI.SetActive(false);
    }

    void Start()
    {
        current = Valid(framesFromLeft) ? framesFromLeft : framesFromRight;
        if (!Valid(current)) return;
        frameIndex = ClosedFrame;
        ShowFrame();
        if (solidCollider != null) solidCollider.enabled = true;
    }

    static bool Valid(Sprite[] f) => f != null && f.Length > 0;

    void Update()
    {
        if (!Valid(current) || interactZone == null) return;

        if (playerCol == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerCol = p.GetComponentInChildren<Collider2D>();
            if (playerCol == null) return;
        }

        bool inZone = interactZone.IsTouching(playerCol);

        if (promptUI != null) promptUI.SetActive(inZone && !wantOpen);

        if (!wantOpen && inZone &&
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            ChooseSide();
            SetOpen(true);
        }
        else if (wantOpen && !inZone)
        {
            SetOpen(false);
        }

        float target = wantOpen ? OpenFrame : ClosedFrame;
        frameIndex = Mathf.MoveTowards(frameIndex, target, frameRate * Time.deltaTime);
        ShowFrame();
    }

    // 依玩家在門的哪一側，選擇要播的那組圖
    void ChooseSide()
    {
        bool playerOnLeft = playerCol.bounds.center.x < transform.position.x;
        var wanted = playerOnLeft ? framesFromLeft : framesFromRight;
        if (!Valid(wanted) || wanted == current) return;

        // 兩組格數相同時，保持目前進度；不同時換算比例
        float ratio = current.Length > 1 ? frameIndex / (current.Length - 1) : 0f;
        current = wanted;
        frameIndex = ratio * (current.Length - 1);
    }

    void ShowFrame()
    {
        sr.sprite = current[Mathf.Clamp(Mathf.RoundToInt(frameIndex), 0, current.Length - 1)];
    }

    void SetOpen(bool open)
    {
        wantOpen = open;
        if (solidCollider != null) solidCollider.enabled = !open;

        var clip = open ? openSound : closeSound;
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, soundVolume);
    }
}