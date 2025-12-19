using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 回合制战斗核心脚本（魔力消耗版）
/// 移除技能冷却，改为魔力消耗系统
/// 智力决定魔力上限和消耗效率
/// </summary>
public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }
    
    private Button attackButton;
    private Button defendButton;
    private TextMeshProUGUI turnText;
    private TextMeshProUGUI logText;
    private ScrollRect logScroll;
    
    private GameObject playerPanel;
    private GameObject enemyPanel;
    
    public int lettersPerSecond = 30; 
    
    [Header("技能处理状态")]
    private bool isProcessingSkill = false;
    
    [Header("玩家技能系统")]
    [SerializeField] private bool enablePlayerSkills = true;
    private bool isPlayerSelectingSkill = false;
    private SkillType selectedPlayerSkill = SkillType.NormalAttack;

    [Header("玩家技能列表")]
    public List<SkillType> playerAvailableSkills = new List<SkillType>();

    /*=====  内部状态 =====*/
    private List<Character> playerParty;
    private List<Character> enemyParty;
    private int currentPlayerIndex = 0;
    private int currentEnemyIndex = 0;
    private BattleState battleState = BattleState.PlayerTurn;
    private bool battleActive = false;

    private Dictionary<Character, EnemyStateMachine> enemyStateMachines = new Dictionary<Character, EnemyStateMachine>();

    /*=====  当前显示的角色 =====*/
    private Character displayedPlayer; // 当前在玩家面板显示的角色
    private Character displayedEnemy; // 当前在敌人面板显示的角色

    /*=====  玩家选择 =====*/
    private ActionType chosenAction = ActionType.Attack;
    private Character targetCharacter = null;

    /*=====  战斗结果 =====*/
    private bool playerWin = false;
    private bool battleEnded = false;
    
    private List<SkillType> alreadyShownSkills = new List<SkillType>();

    /*=====  单例初始化 =====*/
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // 设为持久化

        // 初始化列表，避免空引用
        playerParty = new List<Character>();
        enemyParty = new List<Character>();

        Debug.Log("BattleManager 初始化完成");
    }

    private void Update()
    {
        if (!battleActive) return;

        switch (battleState)
        {
            case BattleState.PlayerTurn:
                // 等待玩家操作
                break;
            case BattleState.EnemyTurn:
                // 已经在协程中处理
                break;
        }
    }

    /*=====  开始战斗 =====*/
public void StartBattle(List<Character> players, List<Character> enemies)
{
    Debug.Log("=== BattleManager.StartBattle 开始 ===");

    
    // 重置状态
    battleEnded = false;
    playerWin = false;
    alreadyShownSkills.Clear();
    ResetBattleButtons();

    // 停止所有可能还在运行的协程
    StopAllCoroutines();

    // 清理之前的战斗状态
    CleanupPreviousBattle();

    // 安全检查
    if (UIManager.Instance == null)
    {
        Debug.LogError("Cannot start battle: UIManager not found!");
        return;
    }

    // 获取UI引用
    GetUIRefsFromUIManager();

    Debug.Log($"UI引用: AttackButton={attackButton != null}, TurnText={turnText != null}");

    if (attackButton == null || turnText == null)
    {
        Debug.LogError("Battle UI components not found! Make sure UI is properly set up.");
        return;
    }

    // 设置新的队伍（确保列表不为空）
    if (players != null)
    {
        playerParty.Clear();
        playerParty.AddRange(players);
    }
    else
    {
        playerParty = new List<Character>();
        Debug.LogWarning("传入的玩家队伍为null，使用空列表");
    }

    if (enemies != null)
    {
        enemyParty.Clear();
        enemyParty.AddRange(enemies);
    }
    else
    {
        enemyParty = new List<Character>();
        Debug.LogWarning("传入的敌人队伍为null，使用空列表");
    }

    // 检查队伍是否有效
    if (playerParty.Count == 0)
    {
        Debug.LogError("Player party is empty!");
        return;
    }

    if (enemyParty.Count == 0)
    {
        Debug.LogError("Enemy party is empty!");
        return;
    }

    Debug.Log($"队伍确认: 玩家 {playerParty.Count} 人, 敌人 {enemyParty.Count} 人");

    // 初始化角色
    InitializeCharacters();
    
    
    currentPlayerIndex = 0;
    currentEnemyIndex = 0;
    battleActive = true;
    battleState = BattleState.PlayerTurn;

    Debug.Log("准备启用战斗UI");

    // 打开 UI
    UIManager.Instance.EnableBattlePanel(true);
    UpdateTurnIndicator();

    // 初始化角色面板
    InitializeCharacterPanels();
    
    // 初始化角色技能
    InitializePlayerSkills(); 

    // 设置按钮回调
    SetupButtonListeners();
    
    // 确保所有按钮可交互
    if (attackButton != null)
    {
        attackButton.interactable = true;
        Debug.Log("攻击按钮已设置为可交互");
    }
    if (defendButton != null)
    {
        defendButton.interactable = true;
        Debug.Log("防御按钮已设置为可交互");
    }
    if (UIManager.Instance != null && UIManager.Instance.SkillButton != null)
    {
        UIManager.Instance.SkillButton.interactable = true;
        Debug.Log("技能按钮已设置为可交互");
    }
    InitializeEnemyStateMachines();

    // 输出战斗开始日志
    UIManager.Instance.Log("=== 战斗开始 ===");
    UIManager.Instance.Log($"玩家队伍: {playerParty.Count} 人");
    UIManager.Instance.Log($"敌人队伍: {enemyParty.Count} 人");
    Debug.Log($"开始初始化敌人状态机，敌人数量: {enemyParty?.Count ?? 0}");

    Debug.Log("=== BattleManager.StartBattle 完成 ===");
}

    /*=====  初始化敌人状态机 =====*/
private void InitializeEnemyStateMachines()
{
    enemyStateMachines.Clear();
    
    Debug.Log($"开始初始化敌人状态机，敌人数量: {enemyParty?.Count ?? 0}");
    
    // 检查enemyParty是否为空
    if (enemyParty == null || enemyParty.Count == 0)
    {
        Debug.LogWarning("敌人队伍为空，无法初始化状态机");
        return;
    }
    
    int initializedCount = 0;
    
    for (int i = 0; i < enemyParty.Count; i++)
    {
        Character enemy = enemyParty[i];
        
        if (enemy == null)
        {
            Debug.LogWarning($"敌人队伍中第{i}个角色为空");
            continue;
        }
        
        Debug.Log($"初始化敌人 {i}: {enemy.name}");
        
        try
        {
            // 1. 检查是否已有状态机组件
            EnemyStateMachine stateMachine = enemy.GetComponent<EnemyStateMachine>();
            
            // 2. 如果没有，根据类型添加
            if (stateMachine == null)
            {
                Debug.Log($"{enemy.name} 没有状态机，正在创建...");
                
               
                // 检查是否有ExtendedEnemyAI组件配置
                if (enemy.TryGetComponent<ExtendedEnemyAI>(out var extendedAI))
                {
                    stateMachine = extendedAI;
                    Debug.Log($"使用现有ExtendedEnemyAI: {enemy.name}");
                }
                else
                {
                    // 检查是否有其他AI组件
                    var basicAI = enemy.GetComponent<BasicEnemyAI>();
                    if (basicAI != null)
                    {
                        stateMachine = basicAI;
                    }
                    else
                    {
                        // 默认使用ExtendedEnemyAI
                        stateMachine = enemy.gameObject.AddComponent<ExtendedEnemyAI>();
                        Debug.Log($"为 {enemy.name} 添加了默认的ExtendedEnemyAI");
                    }
                }
            }
            
            // 3. 确保组件被启用
            if (stateMachine != null)
            {
                stateMachine.enabled = true;
                
                // 4. 初始化状态机
                stateMachine.Initialize(enemy, this);
                
                // 5. 添加到字典
                enemyStateMachines[enemy] = stateMachine;
                
                initializedCount++;
                Debug.Log($"✅ 成功初始化 {enemy.name} 的状态机: {stateMachine.GetType().Name}");
            }
            else
            {
                Debug.LogError($"❌ 无法为 {enemy.name} 创建状态机");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 初始化敌人 {enemy.name} 状态机失败: {e.Message}");
            Debug.LogError(e.StackTrace);
        }
    }
    
    Debug.Log($"敌人状态机初始化完成: {initializedCount}/{enemyParty.Count} 成功");
    
    // 验证所有敌人都已初始化
    ValidateEnemyStateMachines();
}

/*=====  验证所有敌人状态机 =====*/
private void ValidateEnemyStateMachines()
{
    int missingCount = 0;
    
    foreach (var enemy in enemyParty)
    {
        if (enemy == null) continue;
        
        if (!enemyStateMachines.ContainsKey(enemy))
        {
            missingCount++;
            Debug.LogError($"❌ 敌人 {enemy.name} 没有状态机!");
            
            // 尝试紧急修复
            TryFixMissingStateMachine(enemy);
        }
    }
    
    if (missingCount > 0)
    {
        Debug.LogError($"发现 {missingCount} 个敌人没有状态机!");
    }
    else
    {
        Debug.Log("✅ 所有敌人状态机验证通过");
    }
}

/*=====  尝试修复缺失的状态机 =====*/
private void TryFixMissingStateMachine(Character enemy)
{
    try
    {
        Debug.Log($"尝试为 {enemy.name} 创建紧急状态机...");
        
        EnemyStateMachine stateMachine;
        
        // 优先使用ExtendedEnemyAI
        stateMachine = enemy.gameObject.AddComponent<ExtendedEnemyAI>();
        stateMachine.Initialize(enemy, this);
        enemyStateMachines[enemy] = stateMachine;
        
        Debug.Log($"✅ 已为 {enemy.name} 创建紧急状态机: {stateMachine.GetType().Name}");
    }
    catch (System.Exception e)
    {
        Debug.LogError($"紧急创建状态机失败: {e.Message}");
    }
}

    /*=====  清理之前的战斗状态 =====*/
    private void CleanupPreviousBattle()
    {
        Debug.Log("清理之前的战斗状态");

        // 重置所有内部状态
        currentPlayerIndex = 0;
        currentEnemyIndex = 0;
        battleActive = false;
        battleState = BattleState.PlayerTurn;
        battleEnded = false;
        playerWin = false;

        displayedPlayer = null;
        displayedEnemy = null;
        targetCharacter = null;

        // 确保列表存在，不清空引用，只清空内容
        if (playerParty == null)
        {
            playerParty = new List<Character>();
            Debug.Log("重新创建玩家队伍列表");
        }

        if (enemyParty == null)
        {
            enemyParty = new List<Character>();
            Debug.Log("重新创建敌人队伍列表");
        }
    }

    /*=====  初始化角色 =====*/
    private void InitializeCharacters()
    {
        foreach (var c in playerParty)
        {
            if (c != null)
            {
                Debug.Log($"初始化玩家角色: {c.name}");
                c.Initialize();
            }
            else
            {
                Debug.LogWarning("玩家队伍中存在空角色引用");
            }
        }

        foreach (var c in enemyParty)
        {
            if (c != null)
            {
                Debug.Log($"初始化敌人角色: {c.name}");
                c.Initialize();
            }
            else
            {
                Debug.LogWarning("敌人队伍中存在空角色引用");
            }
        }
    }

    /*=====  从UIManager获取UI引用 =====*/
    private void GetUIRefsFromUIManager()
    {
        if (UIManager.Instance == null)
        {
            Debug.LogError("UIManager.Instance is null!");
            return;
        }

        attackButton = UIManager.Instance.AttackButton;
        defendButton = UIManager.Instance.DefendButton;
        turnText = UIManager.Instance.TurnText;

        // 获取角色面板引用
        playerPanel = UIManager.Instance.GetPlayerPanel();
        enemyPanel = UIManager.Instance.GetEnemyPanel();

        if (playerPanel != null) Debug.Log($"成功获取玩家面板: {playerPanel.name}");
        if (enemyPanel != null) Debug.Log($"成功获取敌人面板: {enemyPanel.name}");
    }

    /*=====  初始化角色面板 =====*/
    private void InitializeCharacterPanels()
    {
        // 默认显示第一个玩家和第一个敌人
        if (playerParty != null && playerParty.Count > 0)
        {
            displayedPlayer = playerParty[0];
            if (displayedPlayer != null)
            {
                UpdatePlayerPanel(displayedPlayer);
            }
            else
            {
                Debug.LogWarning("第一个玩家角色为空");
            }
        }

        if (enemyParty != null && enemyParty.Count > 0)
        {
            displayedEnemy = enemyParty[0];
            if (displayedEnemy != null)
            {
                UpdateEnemyPanel(displayedEnemy);
            }
            else
            {
                Debug.LogWarning("第一个敌人角色为空");
            }
        }
    }

    /*=====  更新玩家面板 =====*/
    private void UpdatePlayerPanel(Character character)
    {
        if (UIManager.Instance != null && character != null)
        {
            UIManager.Instance.UpdatePlayerPanel(character);
        }
        else
        {
            if (UIManager.Instance == null) Debug.LogWarning("UIManager.Instance为空");
            if (character == null) Debug.LogWarning("角色为空");
        }
    }

    /*=====  更新敌人面板 =====*/
    private void UpdateEnemyPanel(Character character)
    {
        if (UIManager.Instance != null && character != null)
        {
            UIManager.Instance.UpdateEnemyPanel(character);
        }
        else
        {
            if (UIManager.Instance == null) Debug.LogWarning("UIManager.Instance为空");
            if (character == null) Debug.LogWarning("角色为空");
        }
    }

    /*=====  设置按钮监听 =====*/
    private void SetupButtonListeners()
    {
        // 清除旧的监听器
        if (attackButton != null)
        {
            attackButton.onClick.RemoveAllListeners();
            attackButton.onClick.AddListener(() => ProcessPlayerAction(ActionType.Attack));
            Debug.Log("攻击按钮监听器已设置");
        }
        else
        {
            Debug.LogWarning("攻击按钮为空，无法设置监听器");
        }

        if (defendButton != null)
        {
            defendButton.onClick.RemoveAllListeners();
            defendButton.onClick.AddListener(() => ProcessPlayerAction(ActionType.Defend));
            Debug.Log("防御按钮监听器已设置");
        }
        else
        {
            Debug.LogWarning("防御按钮为空，无法设置监听器");
        }

        // 使用 UIManager 中的技能按钮
        if (UIManager.Instance != null && UIManager.Instance.SkillButton != null)
        {
            UIManager.Instance.SkillButton.onClick.RemoveAllListeners();
            UIManager.Instance.SkillButton.onClick.AddListener(() => ProcessPlayerAction(ActionType.Skill));
            Debug.Log("技能按钮监听器已设置（通过UIManager）");
        }
        else
        {
            Debug.LogWarning("技能按钮为空，无法设置监听器");
        }
    }

    /*=====  隐藏战斗UI =====*/
    private void HideBattleUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.EnableBattlePanel(false);
            Debug.Log("战斗UI已隐藏");
        }
        else
        {
            Debug.LogWarning("UIManager.Instance为空，无法隐藏战斗UI");
        }
    }

    /*=====  每帧更新 =====*/
    public void HandleUpdate()
    {
        if (!battleActive) return;

        switch (battleState)
        {
            case BattleState.PlayerTurn:
                // 等待玩家操作
                break;
            case BattleState.EnemyTurn:
                // 已经在协程中处理
                break;
        }
    }

    /*=====  玩家操作处理 =====*/
    private void ProcessPlayerAction(ActionType action)
    {
        if (!battleActive)
        {
            Debug.LogWarning("战斗未激活，无法处理玩家操作");
            return;
        }

        if (battleState != BattleState.PlayerTurn)
        {
            Debug.LogWarning("不是玩家回合，无法操作");
            return;
        }

        chosenAction = action;

        // 检查队伍状态
        if (playerParty == null || playerParty.Count == 0)
        {
            Debug.LogError("玩家队伍为空或null!");
            return;
        }

        // 确保当前玩家索引有效
        if (currentPlayerIndex >= playerParty.Count)
        {
            currentPlayerIndex = 0;
        }

        Character attacker = playerParty[currentPlayerIndex];
        if (attacker == null)
        {
            Debug.LogError($"玩家{currentPlayerIndex}为空!");
            MoveToNextPlayer();
            return;
        }

        if (!attacker.IsAlive)
        {
            Debug.Log($"{attacker.name} 已死亡，跳过回合");
            MoveToNextPlayer();
            return;
        }

        Character defender = targetCharacter ?? GetNearestAliveEnemy();

        if (defender == null || !defender.IsAlive)
        {
            defender = GetNearestAliveEnemy();
            if (defender == null)
            {
                Debug.Log("没有存活的敌人");
                CheckBattleEnd();
                return;
            }
        }

        switch (chosenAction)
        {
            case ActionType.Attack:
                ExecuteAttack(attacker, defender);
                MoveToNextPlayer();
                break;
            
            case ActionType.Defend:
                UIManager.Instance.Log($"{attacker.name} 选择了防御，下一回合伤害减半。");
                attacker.SetDefending(true);
                MoveToNextPlayer();
                break;
            
            case ActionType.Skill:
                // 检查是否已经在处理技能
                if (isProcessingSkill)
                {
                    Debug.LogWarning("正在处理技能中，请等待...");
                    return;
                }
    
                // 检查技能面板是否已经打开
                if (UIManager.Instance != null && UIManager.Instance.IsSkillPanelActive())
                {
                    Debug.Log("技能面板已打开，不再重复打开");
                    return;
                }
    
                // 打开技能选择面板
                ShowSkillSelectionPanel(attacker);
                break;
        }
    }

    /*===== 添加技能选择面板方法 =====*/

    /// <summary>
    /// 显示技能选择面板
    /// </summary>
    private void ShowSkillSelectionPanel(Character player)
    {
        if (UIManager.Instance == null)
        {
            Debug.LogWarning("UIManager.Instance为空");
            return;
        }
    
        // 检查技能面板是否已经打开
        if (UIManager.Instance.IsSkillPanelActive())
        {
            Debug.Log("技能面板已打开，不再重复打开");
            return;
        }
    
        // 获取玩家可用的技能（基于魔力）
        List<SkillType> availableSkills = GetAvailableSkillsForPlayer(player);
    
        if (availableSkills.Count > 0)
        {
            UIManager.Instance.Log($"{player.name}，请选择一个技能！");
            UIManager.Instance.ShowSkillSelection(availableSkills);
            isPlayerSelectingSkill = true;
        }
        else
        {
            UIManager.Instance.Log($"{player.name} 魔力不足，无法使用任何技能！");
        }
    }

    /// <summary>
    /// 获取玩家当前可用的技能（基于魔力）
    /// </summary>
    private List<SkillType> GetAvailableSkillsForPlayer(Character player)
    {
        List<SkillType> availableSkills = new List<SkillType>();
        
        foreach (var skill in playerAvailableSkills)
        {
            // 检查魔力是否足够
            if (AttributeCheck.HasEnoughMana(player, skill))
            {
                availableSkills.Add(skill);
            }
        }
        
        return availableSkills;
    }

    /// <summary>
    /// 移动到下一个玩家
    /// </summary>
    private void MoveToNextPlayer()
    {
        // 确保技能面板已关闭
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ForceCloseSkillPanel();
        }
    
        // 原有的逻辑...
        if (!battleActive)
        {
            Debug.LogWarning("战斗未激活，无法移动");
            return;
        }

        if (playerParty == null)
        {
            Debug.LogError("玩家队伍为空，无法移动到下一个玩家");
            return;
        }

        // 寻找下一个存活的玩家
        int originalIndex = currentPlayerIndex;
        bool foundNextPlayer = false;

        do
        {
            currentPlayerIndex = (currentPlayerIndex + 1) % playerParty.Count;

            // 检查是否回到起点
            if (currentPlayerIndex == originalIndex)
            {
                // 已经检查完所有玩家，没有找到存活的玩家
                break;
            }

            Character nextPlayer = playerParty[currentPlayerIndex];
            if (nextPlayer != null && nextPlayer.IsAlive)
            {
                foundNextPlayer = true;
                break;
            }
        } while (currentPlayerIndex != originalIndex);

        if (!foundNextPlayer)
        {
            // 没有找到存活的玩家，或者所有玩家都已行动，切换到敌人回合
            Debug.Log("所有玩家行动完毕或没有存活的玩家，切换到敌人回合");
            battleState = BattleState.EnemyTurn;
            UpdateTurnIndicator();
            StartCoroutine(EnemyTurnRoutine());
        }
        else
        {
            // 找到下一个存活的玩家，更新指示器
            UpdateTurnIndicator();
        }
    }

    /*=====  敌方回合 =====*/
    private IEnumerator EnemyTurnRoutine()
    {
        Debug.Log("敌人回合开始");

        yield return new WaitForSeconds(1f);

        if (enemyParty == null || enemyParty.Count == 0)
        {
            Debug.LogError("敌人队伍为空或null!");
            EndTurn();
            yield break;
        }

        // 所有敌人行动
        for (int i = 0; i < enemyParty.Count; i++)
        {
            if (!battleActive)
            {
                Debug.Log("战斗已结束，停止敌人回合");
                yield break;
            }

            Character attacker = enemyParty[i];
            if (attacker == null)
            {
                Debug.LogWarning($"敌人{i}为空，跳过");
                continue;
            }

            if (!attacker.IsAlive)
            {
                Debug.Log($"{attacker.name} 已死亡，跳过行动");
                continue;
            }

            // 更新敌人状态机
            if (enemyStateMachines.ContainsKey(attacker))
            {
                enemyStateMachines[attacker].UpdateStateMachine();
            }

            Character defender = GetNearestAlivePlayer();

            if (defender != null && defender.IsAlive)
            {
                // 使用状态机决定行动
                ExecuteEnemyAction(attacker, defender);
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                Debug.Log("没有存活的玩家");
            }

            // 检查战斗是否结束
            if (!playerParty.Exists(c => c != null && c.IsAlive) ||
                !enemyParty.Exists(c => c != null && c.IsAlive))
            {
                CheckBattleEnd();
                yield break;
            }
        }

        EndTurn();
    }

    private void ExecuteEnemyAction(Character attacker, Character defender)
{
    if (!enemyStateMachines.ContainsKey(attacker))
    {
        Debug.LogWarning($"敌人 {attacker.name} 没有状态机，使用默认攻击");
        ExecuteAttack(attacker, defender);
        return;
    }

    EnemyStateMachine stateMachine = enemyStateMachines[attacker];
    ActionType action = stateMachine.GetAction();
    SkillType skill = stateMachine.GetSkill(); // 先获取技能类型

    Debug.Log($"{attacker.name} 状态机决策: 状态={stateMachine.GetCurrentState()}, 行动={action}, 技能={skill}");

    switch (action)
    {
        case ActionType.Attack:
        case ActionType.Skill:
            // 根据技能类型选择正确的目标
            Character skillTarget = GetTargetForEnemySkill(attacker, defender, skill, stateMachine);
            
            if (skillTarget == null)
            {
                Debug.LogWarning($"无法为技能 {skill} 找到目标，使用默认目标");
                skillTarget = defender;
            }
            
            StartCoroutine(ExecuteEnemySkillCoroutine(attacker, skillTarget, skill, stateMachine));
            break;

        case ActionType.Defend:
            UIManager.Instance.Log($"{attacker.name} 选择了防御，下一回合伤害减半。");
            attacker.SetDefending(true);
            break;
    }

    // 显示敌人状态信息
    DisplayEnemyStateInfo(attacker, stateMachine);
}

/// <summary>
/// 为敌人技能选择目标
/// </summary>
private Character GetTargetForEnemySkill(Character attacker, Character defaultTarget, SkillType skill, EnemyStateMachine stateMachine)
{
    // 如果是ExtendedEnemyAI，使用其目标选择逻辑
    if (stateMachine is ExtendedEnemyAI extendedAI)
    {
        return extendedAI.GetTargetForSkill(skill, this);
    }
    
    // 默认逻辑
    switch (skill)
    {
        case SkillType.Heal:
        case SkillType.Buff:
            // 治疗和增益技能对自己使用
            Debug.Log($"{attacker.name} 使用{skill}技能，目标改为自己");
            return attacker;
            
        case SkillType.Debuff:
        case SkillType.AOE:
        case SkillType.Ultimate:
        case SkillType.NormalAttack:
        case SkillType.HeavyAttack:
        default:
            // 其他技能使用默认目标（玩家）
            return defaultTarget;
    }
}

private IEnumerator ExecuteEnemySkillCoroutine(Character attacker, Character defender, SkillType skill, EnemyStateMachine stateMachine)
{
    Debug.Log($"{attacker.name} 使用技能: {skill}，目标: {defender?.name ?? "null"}");
    
    // 验证技能目标是否合理
    if (skill == SkillType.Heal || skill == SkillType.Buff)
    {
        if (playerParty.Contains(defender))
        {
            Debug.LogError($"❌ 错误：敌人 {attacker.name} 的治疗/增益技能错误地以玩家 {defender.name} 为目标！");
            // 修正目标为自己
            defender = attacker;
        }
    }
    
    // 使用SkillSystem执行技能
    yield return StartCoroutine(SkillSystem.ExecuteSkill(
        attacker, 
        defender, 
        skill, 
        this,
        false // 不是玩家行动
    ));
    
    // 记录技能使用
    stateMachine.RecordSkillUse(skill);
}
    /*=====  执行敌人攻击 =====*/
    private void ExecuteEnemyAttack(Character attacker, Character defender, SkillType skill)
    {
        string skillName = GetSkillName(skill);
        int damage = CalculateSkillDamage(attacker, defender, skill);

        if (AttributeCheck.DoesAttackHit(attacker, defender))
        {
            defender.TakeDamage(damage);
            UIManager.Instance.Log($"{attacker.name} 使用【{skillName}】对 {defender.name} 造成 {damage} 点伤害！");

            // 更新角色面板
            UpdateCharacterPanelsAfterAttack(attacker, defender);

            if (!defender.IsAlive)
            {
                UIManager.Instance.Log($"{defender.name} 已经倒下！");
                CheckBattleEnd();
            }
        }
        else
        {
            UIManager.Instance.Log($"{attacker.name} 的【{skillName}】被 {defender.name} 闪避！");
        }
    }

    /*=====  执行敌人技能 =====*/
    private void ExecuteEnemySkill(Character attacker, Character defender, SkillType skill)
    {
        // 使用SkillSystem执行技能
        StartCoroutine(SkillSystem.ExecuteSkill(
            attacker, 
            defender, 
            skill, 
            this,
            false // 不是玩家行动
        ));
    
        // 记录技能使用（如果是扩展AI）
        if (enemyStateMachines.ContainsKey(attacker))
        {
            ExtendedEnemyAI extendedAI = enemyStateMachines[attacker] as ExtendedEnemyAI;
            if (extendedAI != null)
            {
                extendedAI.RecordSkillUse(skill);
            }
            else
            {
                // 使用基础状态机的记录方法
                enemyStateMachines[attacker].RecordSkillUse(skill);
            }
        }
    }

    /*=====  获取技能名称 =====*/
    private string GetSkillName(SkillType skill)
    {
        switch (skill)
        {
            case SkillType.NormalAttack: return "普通攻击";
            case SkillType.HeavyAttack: return "重击";
            case SkillType.Heal: return "治疗术";
            case SkillType.Buff: return "力量强化";
            case SkillType.Debuff: return "虚弱诅咒";
            case SkillType.AOE: return "范围打击";
            case SkillType.Ultimate: return "终极技";
            default: return "攻击";
        }
    }

    /*=====  计算技能伤害 =====*/
    private int CalculateSkillDamage(Character attacker, Character defender, SkillType skill)
    {
        int baseDamage = AttributeCheck.CalculateDamage(attacker, defender);

        switch (skill)
        {
            case SkillType.HeavyAttack:
                return (int)(baseDamage * 1.5f);
            case SkillType.Ultimate:
                return baseDamage * 2;
            case SkillType.AOE:
                return (int)(baseDamage * 0.8f);
            default:
                return baseDamage;
        }
    }

    /*=====  执行范围技能 =====*/
    private void ExecuteAOESkill(Character attacker)
    {
        int damage = (int)(AttributeCheck.CalculateDamage(attacker, null) * 0.7f);
        int hitCount = 0;

        foreach (var player in playerParty)
        {
            if (player != null && player.IsAlive)
            {
                player.TakeDamage(damage);
                hitCount++;
            }
        }

        UIManager.Instance.Log($"{attacker.name} 使用范围技能，对 {hitCount} 名玩家造成 {damage} 点伤害！");

        // 更新所有玩家面板
        foreach (var player in playerParty)
        {
            if (player != null)
            {
                UpdatePlayerPanel(player);
            }
        }

        CheckBattleEnd();
    }

    /*=====  执行终极技能 =====*/
    private void ExecuteUltimateSkill(Character attacker, Character defender)
    {
        int damage = AttributeCheck.CalculateDamage(attacker, defender) * 3;

        if (AttributeCheck.DoesAttackHit(attacker, defender))
        {
            defender.TakeDamage(damage);
            UIManager.Instance.Log($"{attacker.name} 发动终极技能，对 {defender.name} 造成毁灭性的 {damage} 点伤害！");

            UpdateCharacterPanelsAfterAttack(attacker, defender);

            if (!defender.IsAlive)
            {
                UIManager.Instance.Log($"{defender.name} 被击败！");
                CheckBattleEnd();
            }
        }
        else
        {
            UIManager.Instance.Log($"{attacker.name} 的终极技能被 {defender.name} 侥幸躲过！");
        }
    }

    /*=====  显示敌人状态信息 =====*/
    private void DisplayEnemyStateInfo(Character enemy, EnemyStateMachine stateMachine)
    {
        if (stateMachine != null)
        {
            string stateInfo = $"{enemy.name} (阶段{stateMachine.GetCurrentPhase()}: {stateMachine.GetStateDescription()})";

            // 可以在UI上显示敌人状态信息
            if (UIManager.Instance != null)
            {
                // 这里可以添加显示敌人状态的UI逻辑
            }
        }
    }

    /*=====  结束回合 =====*/
    private void EndTurn()
    {
        if (!battleActive) return;

        if (battleState == BattleState.EnemyTurn)
        {
            // 敌人回合结束，切换回玩家回合
            battleState = BattleState.PlayerTurn;
            currentPlayerIndex = 0; // 重置到第一个玩家

            // 确保当前玩家是存活的
            bool foundAlivePlayer = false;
            for (int i = 0; i < playerParty.Count; i++)
            {
                Character player = playerParty[i];
                if (player != null && player.IsAlive)
                {
                    currentPlayerIndex = i;
                    foundAlivePlayer = true;
                    break;
                }
            }

            if (!foundAlivePlayer)
            {
                Debug.Log("没有存活的玩家，战斗结束");
                CheckBattleEnd();
                return;
            }

            UpdateTurnIndicator();
            Debug.Log("敌人回合结束，切换回玩家回合");
        }
    }

    /*=====  攻击实现 =====*/
    private void ExecuteAttack(Character attacker, Character defender)
    {
        if (attacker == null || defender == null)
        {
            Debug.LogError("攻击者或防御者为空");
            return;
        }

        if (!attacker.IsAlive || !defender.IsAlive)
        {
            Debug.LogWarning("攻击者或防御者已死亡，无法攻击");
            return;
        }

        if (AttributeCheck.DoesAttackHit(attacker, defender))
        {
            int dmg = AttributeCheck.CalculateDamage(attacker, defender);
            if (defender.isDefeated)
            {
                dmg /= 2;
                defender.isDefeated = false;
            }

            defender.TakeDamage(dmg);

            // 特别注意：这里是敌人日志生成的地方
            bool isEnemyAttacker = enemyParty.Contains(attacker);
            bool isEnemyDefender = enemyParty.Contains(defender);

            string logMessage = $"{attacker.name} 对 {defender.name} 造成 {dmg} 点伤害！";

            Debug.Log($"【敌人日志调试】");
            Debug.Log($"攻击者: {attacker.name} (是否敌人: {isEnemyAttacker})");
            Debug.Log($"防御者: {defender.name} (是否敌人: {isEnemyDefender})");
            Debug.Log($"原始日志消息: '{logMessage}'");
            Debug.Log($"消息长度: {logMessage.Length}");
            Debug.Log($"前10个字符: {logMessage.Substring(0, Math.Min(10, logMessage.Length))}");

            UIManager.Instance.Log(logMessage);

            // 更新角色面板
            UpdateCharacterPanelsAfterAttack(attacker, defender);

            if (!defender.IsAlive)
            {
                string defeatMessage = $"{defender.name} 已经倒下！";
                Debug.Log($"【敌人倒下日志】原始消息: '{defeatMessage}' (长度: {defeatMessage.Length})");
                UIManager.Instance.Log(defeatMessage);

                // 检查战斗是否结束
                CheckBattleEnd();
            }
        }
        else
        {
            string missMessage = $"{attacker.name} 的攻击被 {defender.name} 闪避！";
            Debug.Log($"【闪避日志】原始消息: '{missMessage}' (长度: {missMessage.Length})");
            UIManager.Instance.Log(missMessage);
        }
    }

    /*=====  攻击后更新角色面板 =====*/
    private void UpdateCharacterPanelsAfterAttack(Character attacker, Character defender)
    {
        // 检查队伍是否存在
        if (playerParty == null || enemyParty == null)
        {
            Debug.LogWarning("队伍为空，无法更新角色面板");
            return;
        }

        // 如果是玩家攻击，更新敌人面板
        if (playerParty.Contains(attacker) && enemyParty.Contains(defender))
        {
            UpdateEnemyPanel(defender);
        }
        // 如果是敌人攻击，更新玩家面板
        else if (enemyParty.Contains(attacker) && playerParty.Contains(defender))
        {
            UpdatePlayerPanel(defender);
        }
        else
        {
            Debug.LogWarning($"无法确定攻击者{attacker?.name}和防御者{defender?.name}的队伍归属");
        }
    }
    
    /*=====  检查战斗是否结束 =====*/
    private void CheckBattleEnd()
    {
        if (!battleActive || battleEnded) return;

        // 检查队伍是否存在
        if (playerParty == null || enemyParty == null)
        {
            Debug.LogError("队伍为空，无法检查战斗结束");
            EndBattle(false);
            return;
        }

        bool playersAlive = playerParty.Exists(c => c != null && c.IsAlive);
        bool enemiesAlive = enemyParty.Exists(c => c != null && c.IsAlive);

        Debug.Log($"检查战斗结束: 玩家存活={playersAlive}, 敌人存活={enemiesAlive}");

        if (!enemiesAlive)
        {
            playerWin = true;
        
            // 检查是否是Boss战斗
            if (IsBossBattle())
            {
                string bossName = GetBossName();
                Debug.Log($"Boss战斗胜利，显示GameEndMenu，Boss: {bossName}");
            
                // 直接显示GameEndMenu
                ShowGameEndMenuForBoss(true, bossName);
            }
            else
            {
                // 普通战斗胜利，走原来的流程
                UIManager.Instance.Log("=== 战斗胜利！ ===");
                UIManager.Instance.Log("正在计算战斗奖励...");
            
                // 延迟一小段时间，让玩家看到胜利消息
                StartCoroutine(DelayedEndBattle(true, 1.0f));
            }
        }
        else if (!playersAlive)
        {
            playerWin = false;
        
            // 检查是否是Boss战斗
            if (IsBossBattle())
            {
                string bossName = GetBossName();
                Debug.Log($"Boss战斗失败，显示GameEndMenu，Boss: {bossName}");
            
                // 直接显示GameEndMenu
                ShowGameEndMenuForBoss(false, bossName);
            }
            else
            {
                // 普通战斗失败
                UIManager.Instance.Log("=== 玩家失败... ===");
            
                // 立即结束战斗（失败没有奖励）
                StartCoroutine(DelayedEndBattle(false, 1.0f));
            }
        }
    }

/*=====  延迟结束战斗 =====*/
    private IEnumerator DelayedEndBattle(bool isPlayerWin, float delay)
    {
        yield return new WaitForSeconds(delay);
        EndBattle(isPlayerWin);
    }

/*=====  检查是否是Boss战斗 =====*/
private bool IsBossBattle()
{
    if (enemyParty == null) return false;

    foreach (var enemy in enemyParty)
    {
        if (enemy != null)
        {
            // 检查是否为BOSS（标签或名称包含"Boss"）
            if (enemy.CompareTag("Boss") || enemy.name.Contains("Boss"))
            {
                return true;
            }
        }
    }

    return false;
}
/*=====  获取Boss名字 =====*/
    private string GetBossName()
    {
        if (enemyParty == null) return "";

        foreach (var enemy in enemyParty)
        {
            if (enemy != null)
            {
                // 检查是否为BOSS
                if (enemy.CompareTag("Boss") || enemy.name.Contains("Boss"))
                {
                    return enemy.name;
                }
            }
        }

        return "";
    }

    /*=====  辅助函数 =====*/
    private Character GetNearestAliveEnemy()
    {
        if (enemyParty == null)
        {
            Debug.LogWarning("enemyParty为空");
            return null;
        }

        foreach (var c in enemyParty)
        {
            if (c != null && c.IsAlive) return c;
        }

        return null;
    }

    private Character GetNearestAlivePlayer()
    {
        if (playerParty == null)
        {
            Debug.LogWarning("playerParty为空");
            return null;
        }

        foreach (var c in playerParty)
        {
            if (c != null && c.IsAlive) return c;
        }

        return null;
    }

    private Character GetCurrentCharacter()
    {
        if (battleState == BattleState.PlayerTurn)
        {
            if (playerParty != null && currentPlayerIndex < playerParty.Count)
            {
                return playerParty[currentPlayerIndex];
            }
        }
        else
        {
            if (enemyParty != null && currentEnemyIndex < enemyParty.Count)
            {
                return enemyParty[currentEnemyIndex];
            }
        }

        Debug.LogWarning($"无法获取当前角色: battleState={battleState}, playerParty={playerParty}, currentPlayerIndex={currentPlayerIndex}");
        return null;
    }

    private void UpdateTurnIndicator()
    {
        Character current = GetCurrentCharacter();
        if (current != null && UIManager.Instance != null)
        {
            UIManager.Instance.UpdateTurnIndicator(current);
        }
        else
        {
            Debug.LogWarning($"无法更新回合指示器: current={current}, UIManager.Instance={UIManager.Instance}");
        }
    }

    /*=====  结束战斗 =====*/
    public void EndBattle(bool isPlayerWin)
    {
        if (IsBossBattle())
        {
            Debug.Log("Boss战斗已由GameEndMenu处理，跳过EndBattle");
            return;
        }

        if (battleEnded) return;

        battleEnded = true;
        Debug.Log($"=== 开始结束战斗，玩家胜利: {isPlayerWin} ===");

        // 立即设置状态，防止其他逻辑继续执行
        battleActive = false;

        // 停止所有协程
        StopAllCoroutines();
        
        ClearAllCharacterBuffs();

        // 注意：不再禁用战斗按钮的交互性，只是隐藏UI
        // 这样不会影响按钮的交互状态
        if (UIManager.Instance != null)
        {
            // 隐藏战斗UI，但不要禁用按钮交互性
            UIManager.Instance.EnableBattlePanel(false);
        }

        // 如果是胜利，先处理奖励，再显示结果
        if (isPlayerWin)
        {
            // 先处理奖励（此时战斗面板还在）
            ProcessAfterBattle(true);
        
            // 延迟一小段时间，让玩家看到奖励信息
            StartCoroutine(ShowBattleResultWithDelay(true, 1.5f));
        }
        else
        {
            // 失败直接显示结果
            UIManager.Instance.ShowBattleResult(false, () =>
            {
                ProcessBattleEndFinal();
            });
        }
    }
    /// <summary>
    /// 清除所有角色的Buff/Debuff效果
    /// </summary>
    private void ClearAllCharacterBuffs()
    {
        Debug.Log("清除所有角色的Buff/Debuff效果");
    
        // 清除玩家Buff
        if (playerParty != null)
        {
            foreach (var player in playerParty)
            {
                if (player != null)
                {
                    player.ClearAllBuffs();
                }
            }
        }
    
        // 清除敌人Buff
        if (enemyParty != null)
        {
            foreach (var enemy in enemyParty)
            {
                if (enemy != null)
                {
                    enemy.ClearAllBuffs();
                }
            }
        }
    }



/*=====  延迟显示战斗结果（让玩家先看到奖励） =====*/
    private IEnumerator ShowBattleResultWithDelay(bool isPlayerWin, float delay)
    {
        yield return new WaitForSeconds(delay);
    
        UIManager.Instance.ShowBattleResult(isPlayerWin, () =>
        {
            ProcessBattleEndFinal();
        });
    }

    /// <summary>
    /// 最终处理战斗结束
    /// </summary>
    private void ProcessBattleEndFinal()
    {
        Debug.Log("所有战斗结束消息播放完毕，执行最终结束逻辑");

        // 确保战斗UI完全关闭
        if (UIManager.Instance != null)
        {
            // 清空对话框
            UIManager.Instance.ClearDialog();
        
            // 强制关闭技能面板
            UIManager.Instance.ForceCloseSkillPanel();
        
            // 确保战斗UI已隐藏
            UIManager.Instance.EnableBattlePanel(false);
        }
        

        // 通知主控制器
        if (GameController.Instance != null)
        {
            GameController.Instance.EndBattle();
        }
        else
        {
            Debug.LogWarning("GameController.Instance为空");
        }

        // 清理状态
        CleanupBattleState();

        Debug.Log("=== 战斗结束完成 ===");
    }
    /*=====  处理战斗结束后的逻辑 =====*/
    private void ProcessAfterBattle(bool isPlayerWin)
    {
        if (isPlayerWin)
        {
            Debug.Log("玩家胜利，处理胜利后逻辑");
        
            // 先显示奖励（战斗面板还在）
            ShowBattleRewards();
            // 延迟一点时间，让玩家看到奖励
            StartCoroutine(DelayedEnemyCleanup(1.5f));
        }
        else
        {
            Debug.Log("玩家失败，处理失败后逻辑");
            // ... 失败逻辑保持不变
        }
    }

/*=====  显示战斗奖励 =====*/
    private void ShowBattleRewards()
    {
        if (UIManager.Instance != null)
        {
            // 清空之前的日志，让奖励信息更清晰
            UIManager.Instance.ClearDialog();
        }
    
        // 处理奖励
        if (RewardSystem.Instance != null)
        {
            RewardSystem.Instance.ProcessBattleRewards(playerParty, enemyParty);
        }
        else
        {
            UIManager.Instance.Log("未找到奖励系统");
        }
    
        // 显示技能解锁信息（如果有）
       
    }

/*=====  延迟清理敌人 =====*/
    private IEnumerator DelayedEnemyCleanup(float delay)
    {
        yield return new WaitForSeconds(delay);
    
        // 处理敌人
        if (enemyParty != null)
        {
            foreach (var enemy in enemyParty)
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                    Debug.Log($"处理敌人: {enemy.name}");
                }
            }
        }
    }

/*=====  清理战斗状态 =====*/
    public void CleanupBattleState()
    {
        // 重要：不要清空队伍引用，只清空内容
        // 保留列表引用，避免其他地方访问时报空引用
        if (playerParty != null)
        {
            playerParty.Clear();
            Debug.Log("玩家队伍已清空");
        }

        if (enemyParty != null)
        {
            enemyParty.Clear();
            Debug.Log("敌人队伍已清空");
        }

        displayedPlayer = null;
        displayedEnemy = null;
        targetCharacter = null;

        // 重置索引
        currentPlayerIndex = 0;
        currentEnemyIndex = 0;
        battleState = BattleState.PlayerTurn;
        
        ClearAllCharacterBuffs();
    }

    // ===== 公共方法 =====

    /// <summary>
    /// 获取玩家队伍
    /// </summary>
    public List<Character> GetPlayerParty()
    {
        return playerParty;
    }

    /// <summary>
    /// 获取敌人队伍
    /// </summary>
    public List<Character> GetEnemyParty()
    {
        return enemyParty;
    }

    /// <summary>
    /// 检查战斗是否活跃
    /// </summary>
    public bool IsBattleActive()
    {
        return battleActive;
    }
    

    /// <summary>
    /// 玩家是否胜利
    /// </summary>
    public bool DidPlayerWin()
    {
        return playerWin;
    }

    /*=====  重新开始战斗 =====*/
    /// <summary>
    /// 重新开始战斗
    /// </summary>
    public void RestartBattle(List<Character> players, List<Character> enemies)
    {
        Debug.Log("=== BattleManager.RestartBattle 开始 ===");
        
        // 安全检查：检查传入的队伍是否为空
        if (players == null || players.Count == 0)
        {
            Debug.LogError("玩家队伍为空或null！");
            
            // 尝试从当前队伍获取
            if (playerParty != null && playerParty.Count > 0)
            {
                players = new List<Character>(playerParty);
                Debug.Log("使用当前玩家队伍重新开始");
            }
            else
            {
                Debug.LogError("无法获取玩家队伍，重新开始失败");
                return;
            }
        }
        
        if (enemies == null || enemies.Count == 0)
        {
            Debug.LogError("敌人队伍为空或null！");
            
            // 尝试从当前队伍获取
            if (enemyParty != null && enemyParty.Count > 0)
            {
                enemies = new List<Character>(enemyParty);
                Debug.Log("使用当前敌人队伍重新开始");
            }
            else
            {
                Debug.LogError("无法获取敌人队伍，重新开始失败");
                return;
            }
        }
        
        // 停止所有可能还在运行的协程
        StopAllCoroutines();
        
        // 清理之前的战斗状态（但不清理队伍）
        CleanupForRestart();
        
        // 安全检查
        if (UIManager.Instance == null)
        {
            Debug.LogError("Cannot restart battle: UIManager not found!");
            return;
        }
        
        // 重新获取UI引用
        GetUIRefsFromUIManager();
        
        Debug.Log($"UI引用: AttackButton={attackButton != null}, TurnText={turnText != null}");
        
        if (attackButton == null || turnText == null)
        {
            Debug.LogError("Battle UI components not found! Make sure UI is properly set up.");
            return;
        }
        
        // 设置队伍（确保列表不为空）
        if (players != null && players.Count > 0)
        {
            playerParty.Clear();
            playerParty.AddRange(players);
            Debug.Log($"设置玩家队伍: {playerParty.Count} 人");
        }
        else
        {
            Debug.LogError("玩家队伍为空，无法重新开始战斗");
            return;
        }
        
        if (enemies != null && enemies.Count > 0)
        {
            enemyParty.Clear();
            enemyParty.AddRange(enemies);
            Debug.Log($"设置敌人队伍: {enemyParty.Count} 人");
        }
        else
        {
            Debug.LogError("敌人队伍为空，无法重新开始战斗");
            return;
        }
        
        // 检查队伍是否有效
        if (playerParty.Count == 0)
        {
            Debug.LogError("Player party is empty!");
            return;
        }
        
        if (enemyParty.Count == 0)
        {
            Debug.LogError("Enemy party is empty!");
            return;
        }
        
        Debug.Log($"队伍确认: 玩家 {playerParty.Count} 人, 敌人 {enemyParty.Count} 人");
        
        // 初始化角色（确保完全重置）
        InitializeCharactersForRestart();
        
        // 重置战斗状态
        currentPlayerIndex = 0;
        currentEnemyIndex = 0;
        battleActive = true;
        battleEnded = false;
        playerWin = false;
        battleState = BattleState.PlayerTurn;
        
        Debug.Log("准备启用战斗UI");
        
        // 打开 UI
        UIManager.Instance.EnableBattlePanel(true);
        UpdateTurnIndicator();
        
        // 初始化角色面板
        InitializeCharacterPanels();
        
        // 设置按钮回调
        SetupButtonListeners();
        
        // 确保按钮可用
        if (attackButton != null) 
        {
            attackButton.interactable = true;
            Debug.Log("攻击按钮已启用");
        }
        if (defendButton != null) 
        {
            defendButton.interactable = true;
            Debug.Log("防御按钮已启用");
        }
        if (UIManager.Instance.SkillButton != null) 
        {
            UIManager.Instance.SkillButton.interactable = true;
            Debug.Log("技能按钮已启用");
        }
        
        // 输出战斗开始日志
        UIManager.Instance.ClearDialog(); // 清空之前的日志
        UIManager.Instance.Log("=== 战斗重新开始 ===");
        
        Debug.Log("=== BattleManager.RestartBattle 完成 ===");
    }

    /*=====  清理用于重新开始的状态 =====*/
    private void CleanupForRestart()
    {
        Debug.Log("清理战斗状态用于重新开始");

        // 重置所有内部状态
        currentPlayerIndex = 0;
        currentEnemyIndex = 0;
        battleActive = false;
        battleState = BattleState.PlayerTurn;
        battleEnded = false;
        playerWin = false;

        displayedPlayer = null;
        displayedEnemy = null;
        targetCharacter = null;

        // 不要清理队伍列表，保留引用
    }

    /*=====  为重新开始初始化角色 =====*/
    private void InitializeCharactersForRestart()
    {
        // 重置所有角色状态
        ResetAllCharacters();

        // 确保角色组件已初始化
        foreach (var c in playerParty)
        {
            if (c != null)
            {
                Debug.Log($"重新初始化玩家角色: {c.name}");
                c.Initialize();
            }
        }

        foreach (var c in enemyParty)
        {
            if (c != null)
            {
                Debug.Log($"重新初始化敌人角色: {c.name}");
                c.Initialize();
            }
        }
    }

    /*=====  重置所有角色 =====*/
    private void ResetAllCharacters()
    {
        // 重置玩家角色
        if (playerParty != null)
        {
            foreach (var character in playerParty)
            {
                if (character != null)
                {
                    // 完全重置角色
                    character.Initialize();
                    character.IsAlive = true;

                    // 确保游戏对象激活
                    if (character.gameObject != null && !character.gameObject.activeSelf)
                    {
                        character.gameObject.SetActive(true);
                        Debug.Log($"激活玩家角色: {character.name}");
                    }
                }
            }
        }

        // 重置敌人角色
        if (enemyParty != null)
        {
            foreach (var character in enemyParty)
            {
                if (character != null)
                {
                    // 完全重置角色
                    character.Initialize();
                    character.IsAlive = true;

                    // 确保游戏对象激活
                    if (character.gameObject != null && !character.gameObject.activeSelf)
                    {
                        character.gameObject.SetActive(true);
                        Debug.Log($"激活敌人角色: {character.name}");
                    }
                }
            }
        }
    }

    /*=====  简单重新开始 =====*/
    public void SimpleRestart()
    {
        Debug.Log("=== 简单重新开始 ===");
        
        try
        {
            // 1. 停止所有协程
            StopAllCoroutines();
            
            // 2. 打印当前状态
            PrintBattleState();
            
            // 3. 保存当前队伍引用（如果有）
            List<Character> currentPlayers = new List<Character>();
            List<Character> currentEnemies = new List<Character>();
            
            if (playerParty != null && playerParty.Count > 0)
            {
                currentPlayers.AddRange(playerParty);
                Debug.Log($"保存玩家队伍: {currentPlayers.Count}人");
            }
            else
            {
                // 尝试从GameController获取
                if (GameController.Instance != null && GameController.Instance.playerParty != null)
                {
                    currentPlayers.AddRange(GameController.Instance.playerParty);
                    Debug.Log($"从GameController获取玩家队伍: {currentPlayers.Count}人");
                }
            }
            
            if (enemyParty != null && enemyParty.Count > 0)
            {
                currentEnemies.AddRange(enemyParty);
                Debug.Log($"保存敌人队伍: {currentEnemies.Count}人");
            }
            
            // 4. 完全清理状态
            FullCleanup();
            
            // 5. 等待一帧后重新开始
            StartCoroutine(DelayedSimpleRestart(currentPlayers, currentEnemies));
        }
        catch (System.Exception e)
        {
            Debug.LogError($"简单重新开始失败: {e.Message}");
            Debug.LogError(e.StackTrace);
        }
    }

    /*=====  完全清理状态 =====*/
    public void FullCleanup()
    {
        Debug.Log("=== 完全清理战斗状态 ===");
        
        // 停止所有协程
        StopAllCoroutines();
        
        // 重置所有状态
        currentPlayerIndex = 0;
        currentEnemyIndex = 0;
        battleActive = false;
        battleEnded = false;
        playerWin = false;
        battleState = BattleState.PlayerTurn;
        
        displayedPlayer = null;
        displayedEnemy = null;
        targetCharacter = null;
        
        // 重要：不要清空队伍列表，只重置内容
        // 保持列表引用，但确保角色状态重置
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
        
        if (enemyParty != null)
        {
            foreach (var enemy in enemyParty)
            {
                if (enemy != null)
                {
                    enemy.Initialize();
                    enemy.gameObject.SetActive(true);
                }
            }
        }
        
        // 清理UI
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ClearDialog();
            UIManager.Instance.EnableBattlePanel(false);
        }
        
        Debug.Log("战斗状态完全清理完成");
    }

    /*=====  延迟简单重新开始 =====*/
    private IEnumerator DelayedSimpleRestart(List<Character> players, List<Character> enemies)
    {
        yield return new WaitForSeconds(0.1f);
        
        // 检查队伍是否有效
        if (players == null || players.Count == 0)
        {
            Debug.LogError("玩家队伍为空，无法重新开始");
            yield break;
        }
        
        if (enemies == null || enemies.Count == 0)
        {
            Debug.LogError("敌人队伍为空，无法重新开始");
            
            // 尝试创建默认敌人
            enemies = CreateDefaultEnemies();
            if (enemies.Count == 0)
            {
                yield break;
            }
        }
        
        // 重新开始战斗
        StartBattle(players, enemies);
    }

    /*=====  创建默认敌人 =====*/
    private List<Character> CreateDefaultEnemies()
    {
        List<Character> defaultEnemies = new List<Character>();
        
        // 查找场景中的敌人
        Character[] allCharacters = FindObjectsOfType<Character>();
        foreach (var character in allCharacters)
        {
            if (character != null && !playerParty.Contains(character))
            {
                defaultEnemies.Add(character);
            }
        }
        
        if (defaultEnemies.Count == 0)
        {
            // 创建测试敌人
            GameObject enemyObj = new GameObject("TestEnemy_Restart");
            Character testEnemy = enemyObj.AddComponent<Character>();
            testEnemy.name = "测试敌人";
            testEnemy.MaxHealth = 50;
            testEnemy.CurrentHealth = 50;
            defaultEnemies.Add(testEnemy);
        }
        
        return defaultEnemies;
    }

    /*=====  打印战斗状态 =====*/
    public void PrintBattleState()
    {
        Debug.Log("=== 战斗状态调试 ===");
        Debug.Log($"battleActive: {battleActive}");
        Debug.Log($"battleEnded: {battleEnded}");
        Debug.Log($"playerWin: {playerWin}");
        Debug.Log($"battleState: {battleState}");
        Debug.Log($"currentPlayerIndex: {currentPlayerIndex}");
        
        Debug.Log($"玩家队伍: {playerParty?.Count ?? 0}人");
        if (playerParty != null)
        {
            for (int i = 0; i < playerParty.Count; i++)
            {
                var player = playerParty[i];
                Debug.Log($"  玩家{i}: {player?.name ?? "null"} (存活: {player?.IsAlive}, 激活: {player?.gameObject.activeSelf})");
            }
        }
        
        Debug.Log($"敌人队伍: {enemyParty?.Count ?? 0}人");
        if (enemyParty != null)
        {
            for (int i = 0; i < enemyParty.Count; i++)
            {
                var enemy = enemyParty[i];
                Debug.Log($"  敌人{i}: {enemy?.name ?? "null"} (存活: {enemy?.IsAlive}, 激活: {enemy?.gameObject.activeSelf})");
            }
        }
        Debug.Log("===================");
    }

    /*===== 玩家技能处理方法 =====*/

    /// <summary>
    /// 处理玩家技能选择
    /// </summary>
    
    public void ProcessPlayerSkill(SkillType skillType)
    {
        if (!enablePlayerSkills) 
        {
            Debug.LogWarning("玩家技能系统未启用");
            return;
        }
    
        if (!battleActive)
        {
            Debug.LogWarning("战斗未激活，无法使用技能");
            return;
        }
    
        if (battleState != BattleState.PlayerTurn)
        {
            Debug.LogWarning("不是玩家回合，无法使用技能");
            return;
        }
    
        // 检查是否已经在处理技能
        if (isProcessingSkill)
        {
            Debug.LogWarning("正在处理技能中，请等待...");
            return;
        }
    
        // 检查当前玩家是否存活
        Character currentPlayer = GetCurrentPlayer();
        if (currentPlayer == null || !currentPlayer.IsAlive)
        {
            Debug.LogWarning("当前玩家角色不存在或已死亡");
            MoveToNextPlayer();
            return;
        }
    
        // 检查是否拥有该技能
        if (!playerAvailableSkills.Contains(skillType))
        {
            UIManager.Instance.Log($"{currentPlayer.name} 尚未学会该技能！");
            return;
        }
    
        // 记录技能选择
        selectedPlayerSkill = skillType;
    
        // 标记为正在处理技能
        isProcessingSkill = true;
        
        Character target = targetCharacter ?? GetTargetForPlayerSkill(currentPlayer, skillType);
    
        // 执行玩家技能
        StartCoroutine(ExecutePlayerSkillCoroutine(currentPlayer, target, skillType));
    }

    /// <summary>
    /// 获取玩家技能的目标
    /// </summary>
    private Character GetTargetForPlayerSkill(Character user, SkillType skillType)
    {
        // 根据技能类型选择目标
        switch (skillType)
        {
            case SkillType.Heal:
            case SkillType.Buff:
                // 治疗和增益技能默认对自己使用
                return user;
                
            case SkillType.AOE:
                // AOE技能不需要单个目标，会在技能执行中处理
                return GetNearestAliveEnemy();
                
            default:
                // 其他技能选择最近的敌人
                return GetNearestAliveEnemy();
        }
    }

    /// <summary>
    /// 执行玩家技能协程
    /// </summary>
    private IEnumerator ExecutePlayerSkillCoroutine(Character user, Character target, SkillType skillType)
    {
        Debug.Log($"开始执行技能: {SkillSystem.GetSkillName(skillType)}");
    
        string skillName = SkillSystem.GetSkillName(skillType);
    
        // 显示技能使用提示
        UIManager.Instance.Log($"{user.name} 使用了【{skillName}】！");
        yield return new WaitForSeconds(0.3f);
    
        // 确保技能面板已隐藏
        if (UIManager.Instance.IsSkillPanelActive())
        {
            UIManager.Instance.HideSkillSelection();
        }
    
        // 使用SkillSystem执行技能
        yield return StartCoroutine(SkillSystem.ExecuteSkill(
            user, 
            target, 
            skillType, 
            this,
            true // 标记为玩家行动
        ));
    
        // 更新UI
        UpdateCharacterPanelsAfterAction(user, target, skillType);
    
        // 检查战斗是否结束
        CheckBattleEnd();
    
        // 重置技能处理状态
        isProcessingSkill = false;
    
        // 移动到下一个玩家
        MoveToNextPlayer();
    }

    /// <summary>
    /// 初始化玩家技能系统
    /// </summary>
    private void InitializePlayerSkills()
    {
        // 确保至少有普通攻击
        if (!playerAvailableSkills.Contains(SkillType.NormalAttack))
        {
            playerAvailableSkills.Add(SkillType.NormalAttack);
        }
    }

    /// <summary>
    /// 解锁玩家新技能
    /// </summary>
    public void UnlockPlayerSkill(SkillType skill)
    {
        if (!playerAvailableSkills.Contains(skill))
        {
            playerAvailableSkills.Add(skill);
        
            string skillName = SkillSystem.GetSkillName(skill);
            Debug.Log($"玩家解锁了新技能: {skill} ({skillName})");
            Debug.Log($"当前可用技能数: {playerAvailableSkills.Count}");
        }
        else
        {
            Debug.Log($"玩家已经拥有技能: {skill} ({SkillSystem.GetSkillName(skill)})");
        }
    }
     

    /// <summary>
    /// 获取当前玩家角色
    /// </summary>
    public Character GetCurrentPlayer()
    {
        if (playerParty == null || playerParty.Count == 0) return null;
        
        if (currentPlayerIndex >= 0 && currentPlayerIndex < playerParty.Count)
        {
            return playerParty[currentPlayerIndex];
        }
        
        return null;
    }

    /// <summary>
    /// 更新角色面板（行动后）
    /// </summary>
    private void UpdateCharacterPanelsAfterAction(Character attacker, Character defender, SkillType skillType)
    {
        // 根据技能类型更新不同的面板
        switch (skillType)
        {
            case SkillType.Heal:
                // 治疗技能更新使用者面板
                UpdatePlayerPanel(attacker);
                break;
                
            case SkillType.AOE:
                // AOE技能更新所有敌人面板
                if (enemyParty != null)
                {
                    foreach (var enemy in enemyParty)
                    {
                        if (enemy != null)
                        {
                            UpdateEnemyPanel(enemy);
                        }
                    }
                }
                break;
                
            default:
                // 其他技能更新目标面板
                if (enemyParty != null && enemyParty.Contains(defender))
                {
                    UpdateEnemyPanel(defender);
                }
                else if (playerParty != null && playerParty.Contains(defender))
                {
                    UpdatePlayerPanel(defender);
                }
                break;
        }
    }
    
    private void ResetBattleButtons()
    {
        Debug.Log("重置所有战斗按钮状态");
    
        if (attackButton != null)
        {
            attackButton.interactable = true;
            Debug.Log("攻击按钮重置为可交互");
        }
    
        if (defendButton != null)
        {
            defendButton.interactable = true;
            Debug.Log("防御按钮重置为可交互");
        }
    
        if (UIManager.Instance != null && UIManager.Instance.SkillButton != null)
        {
            UIManager.Instance.SkillButton.interactable = true;
            Debug.Log("技能按钮重置为可交互");
        }
    }
    /*=====  显示Boss战斗的GameEndMenu =====*/
    private void ShowGameEndMenuForBoss(bool isVictory, string bossName)
    {
        Debug.Log($"显示Boss战斗结束菜单: 胜利={isVictory}, Boss={bossName}");
    
        // 先清空战斗状态
        battleActive = false;
        battleEnded = true;
        playerWin = isVictory;
    
        // 停止所有协程
        StopAllCoroutines();
    
        // 清空UI日志
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ClearDialog();
            UIManager.Instance.ForceCloseSkillPanel();
        }
    
        // 延迟显示GameEndMenu，让战斗动画完成
        StartCoroutine(DelayedShowGameEndMenu(isVictory, bossName, 0.5f));
    }

/*=====  延迟显示GameEndMenu =====*/
    private IEnumerator DelayedShowGameEndMenu(bool isVictory, string bossName, float delay)
    {
        yield return new WaitForSeconds(delay);
    
        // 隐藏战斗UI
        HideBattleUI();
    
        // 显示GameEndMenu
        if (GameEndMenu.Instance != null)
        {
            GameEndMenu.Instance.ShowGameEndMenu(isVictory, bossName);
            Debug.Log($"GameEndMenu已显示: 胜利={isVictory}, Boss={bossName}");
        }
        else
        {
            Debug.LogError("GameEndMenu.Instance为空");
        
            // 如果没有GameEndMenu，走普通结束流程
            EndBattle(isVictory);
        }
    }
}

/*=====  枚举 =====*/
public enum ActionType
{
    Attack,
    Defend,
    Skill
}

public enum BattleState
{
    PlayerTurn,
    EnemyTurn
}

