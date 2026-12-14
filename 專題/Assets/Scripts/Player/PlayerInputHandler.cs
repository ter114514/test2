using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家輸入偵測器。使用 RebindManager 的共用資產，以事件對外發送輸入。
/// 防禦（Block）已移除；右鍵改為血液凝結（Crystallize）。
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    public event Action<float> OnMove;
    public event Action OnJumpPressed;
    public event Action OnJumpReleased;
    public event Action OnAttackPressed;
    public event Action OnDashPressed;
    public event Action OnUsePotionPressed;
    public event Action OnCastSkillPressed;
    public event Action OnSkill2Pressed;
    public event Action OnSkill3Pressed;
    public event Action OnCrystallizePressed;

    InputActionAsset asset;
    InputActionMap playerMap;
    InputAction moveAction;
    InputAction jumpAction;
    InputAction attackAction;
    InputAction dashAction;
    InputAction usePotionAction;
    InputAction castSkillAction;
    InputAction skill2Action;
    InputAction skill3Action;
    InputAction crystallizeAction;

    bool ready;
    bool subscribed;

    void Awake()
    {
        Setup();
    }

    // 抓 asset 與各 action（Awake 跑一次；OnEnable 若發現沒好會補跑）
    void Setup()
    {
        if (ready) return;

        if (RebindManager.Instance == null)
        {
            Debug.LogError("【PlayerInputHandler】找不到 RebindManager！");
            return;
        }

        asset = RebindManager.Instance.InputActions;
        if (asset == null)
        {
            Debug.LogError("【PlayerInputHandler】InputActions 沒設定。");
            return;
        }

        playerMap = asset.FindActionMap("Player");
        if (playerMap == null)
        {
            Debug.LogError("【PlayerInputHandler】找不到 'Player' Action Map。");
            return;
        }

        moveAction = playerMap.FindAction("Move");
        jumpAction = playerMap.FindAction("Jump");
        attackAction = playerMap.FindAction("Attack");
        dashAction = playerMap.FindAction("Dash");
        usePotionAction = playerMap.FindAction("UsePotion");
        castSkillAction = playerMap.FindAction("CastSkill");
        skill2Action = playerMap.FindAction("Skill2");
        skill3Action = playerMap.FindAction("Skill3");
        crystallizeAction = playerMap.FindAction("Crystallize");

        Debug.Log($"[Input] 用的資產 = {asset.name}，crystallizeAction = {(crystallizeAction == null ? "null 沒找到！" : "OK 抓到了")}");

        ready = true;
    }

    void OnEnable()
    {
        // ★ 若 Awake 還沒跑（執行順序問題），這裡補跑一次
        if (!ready) Setup();
        if (!ready || asset == null) return;   // ★ 防呆：還是沒好就不訂閱，不炸

        asset.Enable();
        Subscribe();
    }

    void OnDisable()
    {
        Unsubscribe();
        if (playerMap != null && playerMap.enabled) playerMap.Disable();
    }

    void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;

        if (moveAction != null) { moveAction.performed += HandleMove; moveAction.canceled += HandleMove; }
        if (jumpAction != null) { jumpAction.performed += HandleJumpPressed; jumpAction.canceled += HandleJumpReleased; }
        if (attackAction != null) attackAction.performed += HandleAttack;
        if (dashAction != null) dashAction.performed += HandleDash;
        if (usePotionAction != null) usePotionAction.performed += HandleUsePotion;
        if (castSkillAction != null) castSkillAction.performed += HandleCastSkill;
        if (skill2Action != null) skill2Action.performed += HandleSkill2;
        if (skill3Action != null) skill3Action.performed += HandleSkill3;
        if (crystallizeAction != null) crystallizeAction.performed += HandleCrystallize;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;

        if (moveAction != null) { moveAction.performed -= HandleMove; moveAction.canceled -= HandleMove; }
        if (jumpAction != null) { jumpAction.performed -= HandleJumpPressed; jumpAction.canceled -= HandleJumpReleased; }
        if (attackAction != null) attackAction.performed -= HandleAttack;
        if (dashAction != null) dashAction.performed -= HandleDash;
        if (usePotionAction != null) usePotionAction.performed -= HandleUsePotion;
        if (castSkillAction != null) castSkillAction.performed -= HandleCastSkill;
        if (skill2Action != null) skill2Action.performed -= HandleSkill2;
        if (skill3Action != null) skill3Action.performed -= HandleSkill3;
        if (crystallizeAction != null) crystallizeAction.performed -= HandleCrystallize;
    }

    void HandleMove(InputAction.CallbackContext ctx) => OnMove?.Invoke(ctx.ReadValue<float>());
    void HandleJumpPressed(InputAction.CallbackContext ctx) => OnJumpPressed?.Invoke();
    void HandleJumpReleased(InputAction.CallbackContext ctx) => OnJumpReleased?.Invoke();
    void HandleAttack(InputAction.CallbackContext ctx) => OnAttackPressed?.Invoke();
    void HandleDash(InputAction.CallbackContext ctx) => OnDashPressed?.Invoke();
    void HandleUsePotion(InputAction.CallbackContext ctx) => OnUsePotionPressed?.Invoke();
    void HandleCastSkill(InputAction.CallbackContext ctx) => OnCastSkillPressed?.Invoke();
    void HandleSkill2(InputAction.CallbackContext ctx) => OnSkill2Pressed?.Invoke();
    void HandleSkill3(InputAction.CallbackContext ctx) => OnSkill3Pressed?.Invoke();

    void HandleCrystallize(InputAction.CallbackContext ctx)
    {
        Debug.Log("[Input] 右鍵 Crystallize 觸發，發送 OnCrystallizePressed");
        OnCrystallizePressed?.Invoke();
    }
}