using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NPCController : MonoBehaviour, Interactable
{
    [Header("对话配置")]
    [SerializeField] private Dialog dialog;

    [Header("战斗配置")]
    [SerializeField] private bool triggerBattleAfterDialog = false;   // 对话结束后触发战斗
    [SerializeField] public List<Character> enemyParty;              // 战斗敌人
    
    [Header("对话后延迟触发战斗")]
    [SerializeField] private float battleStartDelay = 0.5f;          // 对话结束后延迟多少秒开始战斗
    
    [Header("战斗结束后行为")]
    [SerializeField] private bool deactivateAfterBattle = true;      // 战斗结束后是否禁用NPC
    [SerializeField] private bool destroyEnemiesAfterBattle = true;  // 战斗结束后是否销毁敌人

    public BoxCollider2D coll;
    
    private bool battleTriggered = false;
    private bool isActive = true;

    public void Interact()
    {
        if (!isActive) return;
        
        Debug.Log("NPC交互开始，准备播放对话");
        
        // 开始对话
        StartCoroutine(ShowDialogAndTriggerBattle());
    }
    
    private IEnumerator ShowDialogAndTriggerBattle()
    {
        // 显示对话
        yield return DialogManager.Instance.showDialog(dialog);
        
        Debug.Log("对话结束，检查是否需要触发战斗");
        
        // 如设置了战斗触发，告诉 GameController
        if (triggerBattleAfterDialog && !battleTriggered)
        {
            Debug.Log("对话结束，触发战斗");
            
            // 关键修复1：等待对话UI完全关闭
            yield return WaitForDialogToClose();
            
            // 关键修复2：延迟一点时间，确保对话UI完全关闭
            yield return new WaitForSeconds(battleStartDelay);
            
            // 关键修复3：确保GameController不在对话状态
            yield return WaitForGameState(GameState.free);
            
            // 触发战斗
            if (GameController.Instance != null)
            {
                battleTriggered = true;
                GameController.Instance.RequestBattle(this);
                
                // 监听战斗结束事件
                StartCoroutine(WaitForBattleEnd());
            }
            else
            {
                Debug.LogError("GameController.Instance is null!");
            }
        }
    }
    
    /// <summary>
    /// 等待对话UI完全关闭
    /// </summary>
    private IEnumerator WaitForDialogToClose()
    {
        // 检查DialogManager是否还在显示对话
        if (DialogManager.Instance != null)
        {
            // 假设DialogManager有一个IsShowing属性
            // 如果没有，我们需要检查对话框是否可见的其他方式
            float timeout = 2.0f; // 2秒超时
            float elapsed = 0f;
            
            // 等待直到对话框不再显示
            while (elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                
                // 检查游戏状态是否已离开对话状态
                if (GameController.Instance != null && 
                    GameController.Instance.GetCurrentState() != GameState.dialog)
                {
                    Debug.Log("对话UI已关闭，游戏状态: " + GameController.Instance.GetCurrentState());
                    break;
                }
                
                yield return null;
            }
            
            if (elapsed >= timeout)
            {
                Debug.LogWarning("等待对话关闭超时");
            }
        }
    }
    
    /// <summary>
    /// 等待游戏状态达到指定状态
    /// </summary>
    private IEnumerator WaitForGameState(GameState targetState)
    {
        if (GameController.Instance == null) yield break;
        
        float timeout = 2.0f;
        float elapsed = 0f;
        
        while (elapsed < timeout && GameController.Instance.GetCurrentState() != targetState)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        if (elapsed >= timeout)
        {
            Debug.LogWarning($"等待游戏状态 {targetState} 超时，当前状态: {GameController.Instance.GetCurrentState()}");
        }
        else
        {
            Debug.Log($"游戏状态已达到 {targetState}");
        }
    }
    
    private IEnumerator WaitForBattleEnd()
    {
        // 等待战斗结束
        while (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive())
        {
            yield return null;
        }
        
        Debug.Log("战斗结束，处理NPC状态");
        
        // 战斗结束后处理
        ProcessAfterBattle();
    }
    
    private void ProcessAfterBattle()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.DidPlayerWin())
        {
            // 玩家胜利
            Debug.Log("玩家胜利，处理NPC");
            
            if (deactivateAfterBattle)
            {
                // 禁用NPC
                isActive = false;
                gameObject.SetActive(false);
                Debug.Log($"NPC {name} 已被禁用");
            }
            
            if (destroyEnemiesAfterBattle && enemyParty != null)
            {
                // 销毁敌人
                foreach (var enemy in enemyParty)
                {
                    if (enemy != null)
                    {
                        Destroy(enemy.gameObject);
                        Debug.Log($"敌人 {enemy.name} 已被销毁");
                    }
                }
                enemyParty.Clear();
            }
        }
        else
        {
            // 玩家失败，可以重新启用NPC
            Debug.Log("玩家失败，NPC保持活动");
            battleTriggered = false; // 允许再次触发战斗
        }
    }
    
    // 可选：在场景重置时重新激活NPC
    public void ResetNPC()
    {
        isActive = true;
        battleTriggered = false;
        gameObject.SetActive(true);
        
        // 重新初始化敌人
        if (enemyParty != null)
        {
            foreach (var enemy in enemyParty)
            {
                if (enemy != null)
                {
                    enemy.Initialize();
                }
            }
        }
    }
}