using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 扩展的敌人AI - 完整集成版
/// </summary>
public class ExtendedEnemyAI : EnemyStateMachine
{
    [Header("技能配置")]
    public List<SkillType> enemySkills = new List<SkillType>();
    
    [Header("AI行为配置")]
    [SerializeField] private float healThreshold = 0.3f;
    [SerializeField] private float skillUsageChance = 0.4f;
    [SerializeField] private float defensiveSkillChance = 0.3f;
    
    [Header("智力影响")]
    [SerializeField] private bool adjustByIntelligence = true;
    [SerializeField] private float intelligenceSkillBonus = 0.02f; // 每点智力增加的技能使用率
    
    private Dictionary<SkillType, int> skillCooldowns = new Dictionary<SkillType, int>();

    // ===== 初始化 =====
    
    public override void Initialize(Character character, BattleManager manager)
    {
        base.Initialize(character, manager);
    
        InitializeSkillCooldowns();
        AdjustAIBehaviorByIntelligence();
    
        // 确保技能组包含正确的技能
        EnsureSkillTargetingLogic();
    
        Debug.Log($"[AI初始化] {enemyCharacter.name}\n" +
                  $"智力: {enemyCharacter.Intelligence}\n" +
                  $"可用技能: {enemySkills.Count}个\n" +
                  $"AI策略: {GetAIStrategyDescription()}");
    }
    private void EnsureSkillTargetingLogic()
    {
        // 移除不合适的技能（如果智力太低）
        if (enemyCharacter.Intelligence < 10 && enemySkills.Contains(SkillType.Heal))
        {
            enemySkills.Remove(SkillType.Heal);
            Debug.Log($"[AI调整] {enemyCharacter.name} 智力({enemyCharacter.Intelligence})过低，移除治疗技能");
        }
    
        // 确保至少有一个攻击技能
        if (!enemySkills.Contains(SkillType.NormalAttack) && !enemySkills.Contains(SkillType.HeavyAttack))
        {
            enemySkills.Add(SkillType.NormalAttack);
        }
    }
    
    private void InitializeSkillCooldowns()
    {
        skillCooldowns.Clear();
        
        // 添加默认技能
        if (!enemySkills.Contains(SkillType.NormalAttack))
        {
            enemySkills.Add(SkillType.NormalAttack);
        }
        
        // 初始化冷却
        foreach (var skill in enemySkills)
        {
            skillCooldowns[skill] = 0;
        }
    }
    
    private void AdjustAIBehaviorByIntelligence()
    {
        if (!adjustByIntelligence) return;
        
        int intelligence = enemyCharacter.Intelligence;
        
        // 智力影响技能使用倾向
        skillUsageChance += intelligence * intelligenceSkillBonus;
        skillUsageChance = Mathf.Clamp01(skillUsageChance);
        
        // 高智力敌人添加魔法技能
        if (intelligence > 15 && !enemySkills.Contains(SkillType.AOE))
        {
            enemySkills.Add(SkillType.AOE);
            Debug.Log($"[AI调整] 高智力({intelligence})，添加范围技能");
        }
        
        if (intelligence > 20 && !enemySkills.Contains(SkillType.Debuff))
        {
            enemySkills.Add(SkillType.Debuff);
            Debug.Log($"[AI调整] 高智力({intelligence})，添加减益技能");
        }
        
        if (intelligence > 25 && !enemySkills.Contains(SkillType.Ultimate))
        {
            enemySkills.Add(SkillType.Ultimate);
            Debug.Log($"[AI调整] 极高智力({intelligence})，添加终极技能");
        }
        
        // 低智力敌人移除复杂技能
        if (intelligence < 10)
        {
            enemySkills.RemoveAll(s => SkillSystem.IsMagicSkill(s) && s != SkillType.Heal);
            Debug.Log($"[AI调整] 低智力({intelligence})，简化技能组");
        }
    }

    // ===== 核心AI逻辑 =====
    
    public override void UpdateStateMachine()
    {
        base.UpdateStateMachine();
        UpdateSkillCooldowns();
        
        // 动态调整行为
        AdjustBehaviorByCurrentState();
    }
    
    private void UpdateSkillCooldowns()
    {
        List<SkillType> keys = new List<SkillType>(skillCooldowns.Keys);
        foreach (var skill in keys)
        {
            if (skillCooldowns[skill] > 0)
            {
                skillCooldowns[skill]--;
            }
        }
    }
    
    private void AdjustBehaviorByCurrentState()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                skillUsageChance = 0.6f;
                defensiveSkillChance = 0.0f;
                break;
                
            case EnemyStateType.Defensive:
                skillUsageChance = 0.3f;
                defensiveSkillChance = 0.4f;
                
                // 低血量时更倾向于防御
                if (healthPercent < 0.4f)
                {
                    defensiveSkillChance = 0.7f;
                }
                break;
                
            case EnemyStateType.Enraged:
                skillUsageChance = 0.8f;
                defensiveSkillChance = 0.0f;
                break;
                
            case EnemyStateType.Special:
                skillUsageChance = 0.7f;
                defensiveSkillChance = 0.1f;
                break;
        }
        
        // 智力加成
        if (adjustByIntelligence)
        {
            skillUsageChance += enemyCharacter.Intelligence * 0.01f;
        }
    }
    
    public override ActionType GetAction()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        // 智能决策
        if (enemyCharacter.Intelligence > 12)
        {
            // 高智力敌人更聪明
            if (healthPercent < healThreshold && HasSkill(SkillType.Heal) && IsSkillReady(SkillType.Heal))
            {
                return ActionType.Skill; // 优先治疗
            }
            
            if (healthPercent < 0.2f && HasAvailableSkills())
            {
                return ActionType.Skill; // 低血量时使用技能
            }
        }
        
        // 基础决策
        if (Random.value < defensiveSkillChance && healthPercent < 0.5f)
        {
            return ActionType.Defend;
        }
        
        if (Random.value < skillUsageChance && HasAvailableSkills())
        {
            return ActionType.Skill;
        }
        
        return ActionType.Attack;
    }
    
    public override SkillType GetSkill()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        // 根据状态选择技能
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                return SelectAggressiveSkill();
                
            case EnemyStateType.Defensive:
                return SelectDefensiveSkill(healthPercent);
                
            case EnemyStateType.Enraged:
                return SelectEnragedSkill();
                
            case EnemyStateType.Special:
                return SelectSpecialSkill();
                
            default:
                return SkillType.NormalAttack;
        }
    }
    
    // ===== 技能选择策略 =====
    
    private SkillType SelectAggressiveSkill()
    {
        // 高智力敌人优先使用魔法
        if (enemyCharacter.Intelligence > 15)
        {
            if (IsSkillReady(SkillType.Ultimate)) return SkillType.Ultimate;
            if (IsSkillReady(SkillType.AOE)) return SkillType.AOE;
            if (IsSkillReady(SkillType.Debuff)) return SkillType.Debuff;
        }
        
        // 物理攻击
        if (IsSkillReady(SkillType.HeavyAttack)) return SkillType.HeavyAttack;
        
        return SkillType.NormalAttack;
    }
    
    private SkillType SelectDefensiveSkill(float healthPercent)
    {
        // 治疗优先
        if (healthPercent < healThreshold && IsSkillReady(SkillType.Heal))
        {
            return SkillType.Heal;
        }
        
        // 增益/减益
        if (enemyCharacter.Intelligence > 10)
        {
            if (IsSkillReady(SkillType.Buff)) return SkillType.Buff;
            if (IsSkillReady(SkillType.Debuff)) return SkillType.Debuff;
        }
        
        return SkillType.NormalAttack;
    }
    
    private SkillType SelectEnragedSkill()
    {
        // 狂暴状态下使用最强技能
        if (IsSkillReady(SkillType.Ultimate)) return SkillType.Ultimate;
        if (IsSkillReady(SkillType.HeavyAttack)) return SkillType.HeavyAttack;
        if (IsSkillReady(SkillType.AOE)) return SkillType.AOE;
        
        return SkillType.NormalAttack;
    }
    
    private SkillType SelectSpecialSkill()
    {
        List<SkillType> readySkills = GetReadySkills();
        if (readySkills.Count == 0) return SkillType.NormalAttack;
        
        // 智力型偏好魔法技能
        if (enemyCharacter.Intelligence > 12)
        {
            foreach (var skill in readySkills)
            {
                if (SkillSystem.IsMagicSkill(skill))
                {
                    return skill;
                }
            }
        }
        
        return readySkills[Random.Range(0, readySkills.Count)];
    }
    
    // ===== 技能管理 =====
    
    private bool IsSkillReady(SkillType skill)
    {
        return skillCooldowns.ContainsKey(skill) && skillCooldowns[skill] <= 0;
    }
    
    private bool HasAvailableSkills()
    {
        foreach (var skill in enemySkills)
        {
            if (IsSkillReady(skill))
            {
                return true;
            }
        }
        return false;
    }
    
    private bool HasSkill(SkillType skill)
    {
        return enemySkills.Contains(skill);
    }
    
    private List<SkillType> GetReadySkills()
    {
        List<SkillType> readySkills = new List<SkillType>();
        
        foreach (var skill in enemySkills)
        {
            if (IsSkillReady(skill))
            {
                readySkills.Add(skill);
            }
        }
        
        return readySkills;
    }
    
    public void RecordSkillUse(SkillType skill)
    {
        if (skillCooldowns.ContainsKey(skill))
        {
            int baseCooldown = GetBaseCooldown(skill);
            int intelligenceReduction = enemyCharacter.Intelligence / 5; // 每5点智力减少1回合冷却
            int finalCooldown = Mathf.Max(0, baseCooldown - intelligenceReduction);
            
            skillCooldowns[skill] = finalCooldown;
            
            Debug.Log($"[技能冷却] {enemyCharacter.name} 使用 {SkillSystem.GetSkillName(skill)}，" +
                     $"冷却 {finalCooldown} 回合(基础{baseCooldown}-智力减免{intelligenceReduction})");
        }
    }
    
    private int GetBaseCooldown(SkillType skill)
    {
        return skill switch
        {
            SkillType.HeavyAttack => 2,
            SkillType.Heal => 3,
            SkillType.Ultimate => 5,
            SkillType.AOE => 3,
            SkillType.Buff or SkillType.Debuff => 4,
            _ => 0
        };
    }
    
    // ===== 工具方法 =====
    
    public string GetSkillCooldownInfo()
    {
        string info = $"{enemyCharacter.name} 技能状态:\n";
        
        foreach (var kvp in skillCooldowns)
        {
            SkillType skill = kvp.Key;
            int cooldown = kvp.Value;
            
            string skillName = SkillSystem.GetSkillName(skill);
            string status = cooldown > 0 ? $"{cooldown}回合冷却" : "可用";
            
            // 标记魔法技能
            if (SkillSystem.IsMagicSkill(skill))
            {
                skillName = $"✨{skillName}";
            }
            
            info += $"{skillName}: {status}\n";
        }
        
        return info;
    }
    
    public string GetAIStrategyDescription()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        string strategy = $"状态: {currentState}\n";
        strategy += $"血量: {healthPercent:P0}\n";
        strategy += $"智力: {enemyCharacter.Intelligence}\n";
        strategy += $"技能倾向: {(int)(skillUsageChance * 100)}%\n";
        strategy += $"防御倾向: {(int)(defensiveSkillChance * 100)}%\n";
        strategy += $"魔法技能: {(enemyCharacter.Intelligence > 15 ? "高" : enemyCharacter.Intelligence > 10 ? "中" : "低")}";
        
        return strategy;
    }

    /// <summary>
/// 根据技能类型选择目标
/// </summary>
public Character GetTargetForSkill(SkillType skill, BattleManager battleManager)
{
    if (battleManager == null)
    {
        Debug.LogWarning("BattleManager为空");
        return null;
    }
    
    var playerParty = battleManager.GetPlayerParty();
    var enemyParty = battleManager.GetEnemyParty();
    
    if (enemyParty == null || playerParty == null)
    {
        Debug.LogWarning("队伍为空");
        return null;
    }
    
    switch (skill)
    {
        case SkillType.Heal:
            // 治疗技能：选择血量最低的敌人（包括自己）
            return GetLowestHealthAlly(enemyParty, enemyCharacter);
            
        case SkillType.Buff:
            // 增益技能：选择自己
            return enemyCharacter;
            
        case SkillType.Debuff:
            // 减益技能：选择随机存活的玩家
            return GetRandomAlivePlayer(playerParty);
            
        case SkillType.AOE:
            // AOE技能：不需要单个目标，返回任意目标
            return GetRandomAlivePlayer(playerParty);
            
        case SkillType.Ultimate:
            // 终极技能：选择血量最高的玩家
            return GetHighestHealthPlayer(playerParty);
            
        case SkillType.NormalAttack:
        case SkillType.HeavyAttack:
        default:
            // 攻击技能：选择随机存活的玩家
            return GetRandomAlivePlayer(playerParty);
    }
}

/// <summary>
/// 获取血量最低的友方（包括自己）
/// </summary>
private Character GetLowestHealthAlly(List<Character> enemyParty, Character self)
{
    Character lowestHealthAlly = self;
    float lowestHealthPercent = (float)self.CurrentHealth / self.MaxHealth;
    
    foreach (var ally in enemyParty)
    {
        if (ally != null && ally.IsAlive && ally != self)
        {
            float healthPercent = (float)ally.CurrentHealth / ally.MaxHealth;
            if (healthPercent < lowestHealthPercent)
            {
                lowestHealthPercent = healthPercent;
                lowestHealthAlly = ally;
            }
        }
    }
    
    return lowestHealthAlly;
}

/// <summary>
/// 获取随机存活的玩家
/// </summary>
private Character GetRandomAlivePlayer(List<Character> playerParty)
{
    List<Character> alivePlayers = new List<Character>();
    
    foreach (var player in playerParty)
    {
        if (player != null && player.IsAlive)
        {
            alivePlayers.Add(player);
        }
    }
    
    if (alivePlayers.Count == 0)
    {
        return null;
    }
    
    return alivePlayers[Random.Range(0, alivePlayers.Count)];
}

/// <summary>
/// 获取血量最高的玩家
/// </summary>
private Character GetHighestHealthPlayer(List<Character> playerParty)
{
    Character highestHealthPlayer = null;
    int highestHealth = 0;
    
    foreach (var player in playerParty)
    {
        if (player != null && player.IsAlive)
        {
            if (player.CurrentHealth > highestHealth)
            {
                highestHealth = player.CurrentHealth;
                highestHealthPlayer = player;
            }
        }
    }
    
    return highestHealthPlayer;
}
}