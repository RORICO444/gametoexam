using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    free, dialog, largeDialog, menu, battle
}

public class GameController : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;
    [SerializeField] public List<Character> playerParty;
    [SerializeField] private List<Character> enemyParty;
    
    public static GameController Instance { get; private set; }
    private GameEndMenu gameEndMenu;
    private GameState state;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        Debug.Log("GameController 初始化");
        
        // 确保必要的管理器存在
        EnsureManagersExist();
        
        // 对话状态切换
        if (DialogManager.Instance != null)
        {
            DialogManager.Instance.OnShowDialog += () =>
            {
                Debug.Log("对话框显示，切换到对话状态");
                state = GameState.dialog;
                if (playerController != null)
                    playerController.DisableMovement();
            };
            
            DialogManager.Instance.OnHideDialog += () => { 
                Debug.Log("对话框隐藏，尝试切换回自由状态");
                
                if(state == GameState.dialog)
                {
                    state = GameState.free;
                    Debug.Log("成功从对话状态切换回自由状态");
                }
                    
                if (state != GameState.battle && playerController != null)
                    playerController.EnableMovement();
            };
        }
        else
        {
            Debug.LogError("DialogManager.Instance is null!");
        }
        
        // 大型对话状态切换
        if (LargeDialogManager.Instance != null)
        {
            LargeDialogManager.Instance.OnDialogStart += () =>
            {
                Debug.Log("大型对话开始");
                state = GameState.largeDialog;
                if (playerController != null)
                    playerController.DisableMovement();
            };
            
            LargeDialogManager.Instance.OnDialogEnd += () =>
            {
                Debug.Log("大型对话结束");
                if (state == GameState.largeDialog)
                {
                    state = GameState.free;
                    Debug.Log("成功从大型对话状态切换回自由状态");
                }
                    
                if (state != GameState.battle && playerController != null)
                    playerController.EnableMovement();
            };
            
            LargeDialogManager.Instance.OnDialogPause += () =>
            {
                Debug.Log("大型对话暂停");
                if (state == GameState.largeDialog)
                {
                    state = GameState.free;
                    Debug.Log("从大型对话状态切换到自由状态（暂停）");
                }
                    
                if (state != GameState.battle && playerController != null)
                    playerController.EnableMovement();
            };
        }
        else
        {
            Debug.LogWarning("LargeDialogManager.Instance is null!");
        }
    }

    /// <summary>
    /// 确保必要的管理器存在
    /// </summary>
    private void EnsureManagersExist()
    {
        Debug.Log("确保管理器存在");
    
        // 确保BattleManager存在
        if (BattleManager.Instance == null)
        {
            Debug.Log("创建 BattleManager");
            GameObject battleManagerObj = new GameObject("BattleManager");
            battleManagerObj.AddComponent<BattleManager>();
            DontDestroyOnLoad(battleManagerObj);
        }
        else
        {
            Debug.Log("BattleManager 已存在");
        }
    
        // 确保UIManager存在
        if (UIManager.Instance != null)
        {
            Debug.Log("UIManager 已存在");
        }
    
        // 确保GameEndMenu存在
        if (gameEndMenu == null)
        {
            gameEndMenu = FindObjectOfType<GameEndMenu>();
            if (gameEndMenu == null)
            {
                Debug.Log("创建 GameEndMenu");
                GameObject menuObj = new GameObject("GameEndMenu");
                gameEndMenu = menuObj.AddComponent<GameEndMenu>();
                DontDestroyOnLoad(menuObj);
            }
        }
    }

    private void Update()
    {
        if (state == GameState.free)
        {
            if (playerController != null)
                playerController.HandleUpdate();
        }
        else if (state == GameState.menu)
        {
            // 菜单状态 - 不需要更新移动
        }
        else if (state == GameState.dialog && DialogManager.Instance != null)
        {
            DialogManager.Instance.HandleUpdate();
        }
        else if (state == GameState.largeDialog && LargeDialogManager.Instance != null)
        {
            LargeDialogManager.Instance.HandleUpdate();
        }
        else if (state == GameState.battle && BattleManager.Instance != null)
        {
            BattleManager.Instance.HandleUpdate();
        }
    }
    
    // 公共方法：切换游戏状态
    public void SetGameState(GameState newState)
    {
        Debug.Log($"切换游戏状态: {state} -> {newState}");
        GameState previousState = state;
        state = newState;
        
        switch (state)
        {
            case GameState.free:
                if (playerController != null)
                    playerController.EnableMovement();
                break;
            case GameState.dialog:
            case GameState.largeDialog:
            case GameState.menu:
            case GameState.battle:
                if (playerController != null)
                    playerController.DisableMovement();
                break;
        }
    }

    public void EndBattle()
    {
        Debug.Log("战斗结束，切换回自由状态");
        state = GameState.free;
        if (playerController != null)
            playerController.EnableMovement();
    }
    
    // 获取当前状态
    public GameState GetCurrentState()
    {
        return state;
    }

    public void RequestBattle(NPCController npc)
    {
        Debug.Log($"请求战斗，NPC: {(npc != null ? npc.name : "null")}");
        
        if (npc == null)
        {
            Debug.LogError("NPC is null in RequestBattle!");
            return;
        }
        
        if (state == GameState.dialog || state == GameState.largeDialog)
        {
            Debug.LogWarning($"尝试在对话状态({state})中开始战斗，延迟处理...");
            StartCoroutine(DelayedBattleRequest(npc));
            return;
        }
        
        SetGameState(GameState.battle);
        
        List<Character> battlePlayerParty = GetPlayerPartyForBattle();
        List<Character> battleEnemyParty = npc.enemyParty ?? new List<Character>();
        
        if (battlePlayerParty.Count == 0)
        {
            Debug.LogError("Player party is empty for battle!");
            return;
        }
        
        if (battleEnemyParty.Count == 0)
        {
            Debug.LogError("Enemy party is empty for battle!");
            return;
        }
        
        Debug.Log($"开始战斗: {battlePlayerParty.Count} 玩家 vs {battleEnemyParty.Count} 敌人");
        
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.StartBattle(battlePlayerParty, battleEnemyParty);
        }
        else
        {
            Debug.LogError("BattleManager.Instance is null!");
        }
    }
    
    private IEnumerator DelayedBattleRequest(NPCController npc)
    {
        while (state == GameState.dialog || state == GameState.largeDialog)
        {
            Debug.Log($"等待离开对话状态，当前状态: {state}");
            yield return new WaitForSeconds(0.1f);
        }
        
        Debug.Log($"已离开对话状态，当前状态: {state}，开始战斗");
        RequestBattle(npc);
    }
    
    private List<Character> GetPlayerPartyForBattle()
    {
        Debug.Log("获取玩家队伍");
        List<Character> party = new List<Character>();
        
        if (playerParty != null && playerParty.Count > 0)
        {
            Debug.Log($"使用配置的玩家队伍: {playerParty.Count} 人");
            party.AddRange(playerParty);
        }
        else
        {
            Debug.Log("配置的队伍为空，查找场景中的玩家角色");
            
            Character[] allCharacters = FindObjectsOfType<Character>();
            Debug.Log($"找到 {allCharacters.Length} 个Character组件");
            
            foreach (Character character in allCharacters)
            {
                if (character.CompareTag("Player"))
                {
                    Debug.Log($"找到玩家角色: {character.name}");
                    party.Add(character);
                }
            }
            
            if (party.Count == 0 && playerController != null)
            {
                Character playerChar = playerController.GetComponent<Character>();
                if (playerChar != null)
                {
                    Debug.Log($"使用玩家控制器上的Character组件: {playerChar.name}");
                    party.Add(playerChar);
                }
            }
            
            if (party.Count == 0)
            {
                Debug.LogWarning("未找到玩家角色，创建临时测试角色");
                GameObject tempPlayer = new GameObject("TempPlayer");
                Character tempChar = tempPlayer.AddComponent<Character>();
                party.Add(tempChar);
            }
        }
        
        Debug.Log($"最终玩家队伍: {party.Count} 人");
        return party;
    }
   
    public void SimpleRestartBattle()
    {
        Debug.Log("简单的重新开始战斗");
        
        if (BattleManager.Instance != null)
        {
            var playerParty = BattleManager.Instance.GetPlayerParty();
            var enemyParty = BattleManager.Instance.GetEnemyParty();
            
            if (playerParty == null || playerParty.Count == 0)
            {
                playerParty = this.playerParty;
                Debug.Log("使用GameController的玩家队伍");
            }
            
            if (enemyParty == null || enemyParty.Count == 0)
            {
                enemyParty = this.enemyParty;
                Debug.Log("使用GameController的敌人队伍");
            }
            
            if (playerParty != null) ResetPartyCharacters(playerParty);
            if (enemyParty != null) ResetPartyCharacters(enemyParty);
            
            if (playerParty != null && enemyParty != null)
            {
                SetGameState(GameState.battle);
                BattleManager.Instance.StartBattle(playerParty, enemyParty);
            }
        }
    }
    
    /// <summary>
    /// 清理状态以返回主菜单
    /// </summary>
    public void CleanupForMainMenu()
    {
        Debug.Log("=== 清理状态以返回主菜单 ===");
        
        state = GameState.free;
        
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.FullCleanup();
        }
        
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ClearDialog();
            UIManager.Instance.EnableBattlePanel(false);
        }
        
        if (GameEndMenu.Instance != null)
        {
            if (GameEndMenu.Instance.IsMenuShowing())
            {
                GameEndMenu.Instance.HideGameEndMenu();
            }
        }
        
        if (playerController != null)
        {
            playerController.EnableMovement();
        }
        
        if (playerParty != null)
        {
            foreach (var player in playerParty)
            {
                if (player != null)
                {
                    player.Initialize();
                    player.gameObject.SetActive(true);
                }
            }
        }
        
        Debug.Log("主菜单状态清理完成");
    }

    /// <summary>
    /// 开始新游戏
    /// </summary>
    public void NewGame()
    {
        Debug.Log("=== 开始新游戏 ===");
        
        // 清理当前状态
        CleanupForMainMenu();
        
        // 延迟加载游戏场景
        StartCoroutine(LoadGameSceneDelayed());
    }

    private IEnumerator LoadGameSceneDelayed()
    {
        yield return new WaitForSeconds(0.1f);
        
        try
        {
            SceneManager.LoadScene("GameScene");
            Debug.Log("游戏场景加载完成");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"加载游戏场景失败: {e.Message}");
        }
    }

    /// <summary>
    /// 初始化新游戏
    /// </summary>
    private void InitializeNewGame()
    {
        Debug.Log("初始化新游戏");
        
        SetGameState(GameState.free);
        
        if (playerParty != null)
        {
            foreach (var player in playerParty)
            {
                if (player != null)
                {
                    player.Initialize();
                    player.gameObject.SetActive(true);
                }
            }
        }
        
        InitializeEnemies();
        
        if (playerController != null)
        {
            playerController.EnableMovement();
        }
        
        Debug.Log("新游戏初始化完成");
    }

    private void InitializeEnemies()
    {
        Debug.Log("初始化敌人");
        
        if (enemyParty != null)
        {
            enemyParty.Clear();
        }
        else
        {
            enemyParty = new List<Character>();
        }
        
        Character[] allCharacters = FindObjectsOfType<Character>();
        foreach (var character in allCharacters)
        {
            if (character != null && !playerParty.Contains(character))
            {
                character.Initialize();
                character.gameObject.SetActive(true);
                enemyParty.Add(character);
                Debug.Log($"找到敌人: {character.name}");
            }
        }
        
        if (enemyParty.Count == 0)
        {
            Debug.LogWarning("没有找到敌人，创建测试敌人");
            
            GameObject enemyObj = new GameObject("TestEnemy_NewGame");
            Character testEnemy = enemyObj.AddComponent<Character>();
            testEnemy.name = "测试敌人";
            testEnemy.MaxHealth = 50;
            testEnemy.CurrentHealth = 50;
            enemyParty.Add(testEnemy);
        }
        
        Debug.Log($"初始化敌人完成: {enemyParty.Count}个");
    }

    /// <summary>
    /// 重置队伍角色状态
    /// </summary>
    private void ResetPartyCharacters(List<Character> party)
    {
        if (party == null) 
        {
            Debug.LogWarning("尝试重置空队伍");
            return;
        }
        
        Debug.Log($"重置队伍: {party.Count}个角色");
        
        foreach (var character in party)
        {
            if (character != null)
            {
                character.Initialize();
                
                if (character.gameObject != null && !character.gameObject.activeSelf)
                {
                    character.gameObject.SetActive(true);
                    Debug.Log($"激活角色: {character.name}");
                }
                
                Debug.Log($"重置角色: {character.name}");
            }
            else
            {
                Debug.LogWarning("队伍中存在空角色引用");
            }
        }
    }
    
    private List<Character> CreateDefaultEnemyParty()
    {
        List<Character> defaultEnemies = new List<Character>();
        
        Character[] allEnemies = FindObjectsOfType<Character>();
        foreach (var enemy in allEnemies)
        {
            if (enemy != null && enemy.CompareTag("Enemy"))
            {
                defaultEnemies.Add(enemy);
                Debug.Log($"找到敌人: {enemy.name}");
            }
        }
        
        if (defaultEnemies.Count == 0)
        {
            Debug.LogWarning("没有找到敌人，创建测试敌人");
            GameObject testEnemy = new GameObject("TestEnemy");
            Character testCharacter = testEnemy.AddComponent<Character>();
            testCharacter.name = "测试敌人";
            testCharacter.MaxHealth = 50;
            testCharacter.CurrentHealth = 50;
            defaultEnemies.Add(testCharacter);
        }
        
        Debug.Log($"创建默认敌人队伍: {defaultEnemies.Count}人");
        return defaultEnemies;
    }
    
    private void CreateTestBattle()
    {
        Debug.Log("创建测试战斗");
        
        List<Character> testPlayerParty = GetPlayerPartyForBattle();
        List<Character> testEnemyParty = CreateDefaultEnemyParty();
        
        if (testPlayerParty.Count > 0 && testEnemyParty.Count > 0)
        {
            SetGameState(GameState.battle);
            BattleManager.Instance.StartBattle(testPlayerParty, testEnemyParty);
        }
        else
        {
            Debug.LogError("无法创建测试战斗：队伍数据无效");
        }
    }
}