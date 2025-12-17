using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// 游戏结束菜单管理器（战斗胜利或失败时显示）
/// </summary>
public class GameEndMenu : MonoBehaviour
{
    public static GameEndMenu Instance { get; private set; }
    
    [Header("UI组件")]
    [SerializeField] private GameObject gameEndPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI messageText;
    
    [Header("菜单选项")]
    [SerializeField] private Button returnToMenuButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;
    
  
    
    // 内部状态
    private bool isShowing = false;
    private bool isVictory = false;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        Initialize();
    }
    
    private void Initialize()
    {
        if (gameEndPanel != null)
        {
            gameEndPanel.SetActive(false);
        }
        
        SetupButtonListeners();
    }
    
    private void SetupButtonListeners()
    {
        if (returnToMenuButton != null)
        {
            returnToMenuButton.onClick.RemoveAllListeners();
            returnToMenuButton.onClick.AddListener(OnReturnToMenuClicked);
        }
        
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }
        
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(OnQuitClicked);
        }
    }
    
    /// <summary>
    /// 显示游戏结束菜单
    /// </summary>
    public void ShowGameEndMenu(bool isVictory, string bossName = "")
    {
        if (isShowing) return;
        
        isShowing = true;
        this.isVictory = isVictory;
        
        // 显示主面板
        if (gameEndPanel != null)
        {
            gameEndPanel.SetActive(true);
        }
        
        // 更新UI显示和按钮状态
        UpdateUI(bossName);
        
        // 暂停游戏
        Time.timeScale = 0f;
        
        // 禁用其他UI
        if (UIManager.Instance != null)
        {
            UIManager.Instance.EnableBattlePanel(false);
        }
        
        Debug.Log($"显示游戏结束菜单，胜利: {isVictory}");
    }
    
    /// <summary>
    /// 隐藏游戏结束菜单
    /// </summary>
    public void HideGameEndMenu()
    {
        if (!isShowing) return;
        
        isShowing = false;
        
        if (gameEndPanel != null)
        {
            gameEndPanel.SetActive(false);
        }
        
        // 恢复游戏时间
        Time.timeScale = 1f;
        
        Debug.Log("隐藏游戏结束菜单");
    }
    
    /// <summary>
    /// 更新UI显示
    /// </summary>
    private void UpdateUI(string bossName)
    {
        // 设置标题
        if (titleText != null)
        {
            titleText.text = isVictory ? "胜利" : "失败";
            titleText.color = isVictory ? Color.yellow : Color.red;
        }
        
        // 设置消息
        if (messageText != null)
        {
            if (isVictory)
            {
                if (!string.IsNullOrEmpty(bossName))
                {
                    messageText.text = $"你击败了 {bossName}！";
                }
                else
                {
                    messageText.text = "战斗胜利！";
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(bossName))
                {
                    messageText.text = $"你被 {bossName} 击败";
                }
                else
                {
                    messageText.text = "战斗失败";
                }
            }
        }
        
        // 只在失败时启用重新挑战按钮
        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(!isVictory);
            restartButton.interactable = !isVictory;
            
            if (isVictory)
            {
                Debug.Log("胜利状态，禁用重新挑战按钮");
            }
            else
            {
                Debug.Log("失败状态，启用重新挑战按钮");
            }
        }
        
        // 根据胜利/失败设置按钮文本颜色
        if (returnToMenuButton != null)
        {
            var colors = returnToMenuButton.colors;
            colors.normalColor = isVictory ? Color.yellow : Color.white;
            returnToMenuButton.colors = colors;
        }
    }
    
    /// <summary>
    /// 返回主菜单按钮点击
    /// </summary>
    private void OnReturnToMenuClicked()
    {
        Debug.Log("点击返回主菜单");
        
        HideGameEndMenu();
        LoadMainMenu();
    }
    
    /// <summary>
    /// 重新开始按钮点击（只在失败时可用）
    /// </summary>
    private void OnRestartClicked()
    {
        Debug.Log("点击重新挑战");
        
        if (!isVictory) // 双重检查，确保只在失败时可用
        {
            HideGameEndMenu();
            StartCoroutine(RestartBattleDelayed());
        }
    }
    
    /// <summary>
    /// 退出游戏按钮点击
    /// </summary>
    private void OnQuitClicked()
    {
        Debug.Log("点击退出游戏");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    
    /// <summary>
    /// 延迟重新开始战斗
    /// </summary>
    private IEnumerator RestartBattleDelayed()
    {
        yield return new WaitForSeconds(0.1f); // 等待一帧
        
        if (GameController.Instance != null)
        {
            // 重新开始当前战斗
            RestartCurrentBattle();
        }
        else
        {
            Debug.LogError("GameController为空，无法重新开始");
        }
    }
    
    /// <summary>
    /// 重新开始当前战斗
    /// </summary>
    private void RestartCurrentBattle()
    {
        // 简单粗暴的方法：直接调用BattleManager重新开始
        if (BattleManager.Instance != null)
        {
            // 使用BattleManager的简单重新开始方法
            BattleManager.Instance.SimpleRestart();
        }
    }
    
    /// <summary>
    /// 加载主菜单
    /// </summary>
    /// <summary>
    /// 加载主菜单（不卸载Persistent场景）
    /// </summary>
    private void LoadMainMenu()
    {
        Debug.Log("加载主菜单（叠加模式）");
    
        // 清理游戏状态
        CleanupGameState();

        SceneLoad.Instance.OnLoadRequestEvent(SceneLoad.Instance.menuScene, SceneLoad.Instance.menuPosition, true);
    
        // 3. 确保时间恢复正常
        Time.timeScale = 1f;
    
        // 4. 隐藏游戏结束菜单
        HideGameEndMenu();
    }
    
    /// <summary>
    /// 清理游戏状态
    /// </summary>
    private void CleanupGameState()
    {
        // 清理战斗管理器
        if (BattleManager.Instance != null)
        {
            // 使用专门的清理方法
            BattleManager.Instance.FullCleanup();
        }
        
        // 清理UI管理器
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ClearDialog();
            UIManager.Instance.EnableBattlePanel(false);
        }
        
        // 重置游戏控制器状态
        if (GameController.Instance != null)
        {
            GameController.Instance.SetGameState(GameState.free);
            GameController.Instance.CleanupForMainMenu();
        }
        
        Debug.Log("游戏状态已清理");
    }
    
    /// <summary>
    /// 检查是否正在显示
    /// </summary>
    public bool IsMenuShowing()
    {
        return isShowing;
    }
}