using System.Collections.Generic;
using UnityEngine;
using System.Linq; // 需要添加这个命名空间用于LINQ查询

/// <summary>
/// 奖励系统管理器 - 完整分配逻辑版
/// </summary>
public class RewardSystem : MonoBehaviour
{
    public static RewardSystem Instance { get; private set; }
    
    [Header("奖励设置")]
    [SerializeField] private bool enableRewards = true;
    
    [Header("智力奖励设置")]
    [SerializeField] private bool intelligenceAffectsRewards = true;
    [SerializeField] private float intelligenceRewardMultiplier = 0.05f;
    
    [Header("队伍奖励分配")]
    [SerializeField] private RewardDistributionMode distributionMode = RewardDistributionMode.Smart;
    [SerializeField] private bool intelligenceGetsBonus = true;
    
    [Header("分配设置")]
    [SerializeField] private bool ensureMinimumReward = true; // 确保至少获得最小奖励
    [SerializeField] private int minimumExperience = 1; // 最小经验奖励
    [SerializeField] private int minimumAttribute = 0; // 最小属性奖励
    
    [Header("调试")]
    [SerializeField] private bool logRewards = true;
    [SerializeField] private bool logDistributionDetails = false; // 详细分配日志
    
    public enum RewardDistributionMode
    {
        Equal,      // 平均分配
        Smart,      // 智能分配（基于智力）
        Focused     // 专注分配（给最高智力角色）
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        Debug.Log("[奖励系统] 初始化完成");
    }
    
    /// <summary>
    /// 处理战斗奖励
    /// </summary>
    public void ProcessBattleRewards(List<Character> playerParty, List<Character> enemyParty)
    {
        if (!enableRewards || enemyParty == null) return;
    
        RewardAttributes totalRewards = CollectEnemyRewards(enemyParty);
    
        if (totalRewards.IsEmpty)
        {
            if (logRewards) Debug.Log("[奖励系统] 战斗没有提供任何奖励");
            return;
        }
    
        // 显示总奖励信息
        if (logRewards)
        {
            Debug.Log($"[奖励系统] 总奖励: {totalRewards.GetDescription()}");
            Debug.Log($"[奖励系统] 分配模式: {distributionMode}");
        }
    
        // 步骤1：应用属性奖励
        DistributeRewards(playerParty, totalRewards);
    
        // 步骤2：单独处理技能解锁
        ProcessSkillUnlocksSeparately(GetAliveCharacters(playerParty), totalRewards.skillUnlocks);
    
        // 步骤3：显示通知（不包含技能解锁）
        ShowRewardNotification(totalRewards);
    }
    
    /// <summary>
    /// 分配奖励到队伍（主入口）
    /// </summary>
    private void DistributeRewards(List<Character> party, RewardAttributes totalRewards)
    {
        switch (distributionMode)
        {
            case RewardDistributionMode.Equal:
                DistributeEqually(party, totalRewards);
                break;
                
            case RewardDistributionMode.Smart:
                DistributeSmartly(party, totalRewards);
                break;
                
            case RewardDistributionMode.Focused:
                DistributeToHighestIntelligence(party, totalRewards);
                break;
        }
    }
    
    // ===== 平均分配 =====
    
    /// <summary>
    /// 平均分配奖励给所有存活角色
    /// </summary>
    private void DistributeEqually(List<Character> party, RewardAttributes totalRewards)
    {
        List<Character> aliveCharacters = GetAliveCharacters(party);
        
        if (aliveCharacters.Count == 0)
        {
            Debug.LogWarning("[奖励分配] 没有存活的角色可以分配奖励");
            return;
        }
        
        if (logDistributionDetails)
        {
            Debug.Log($"[平均分配] 开始分配，存活角色数: {aliveCharacters.Count}");
            Debug.Log($"[平均分配] 总奖励: {totalRewards.GetShortDescription()}");
        }
        
        // 计算每人分得的奖励
        RewardAttributes perPersonReward = CalculateEqualReward(totalRewards, aliveCharacters.Count);
        
        if (logDistributionDetails)
        {
            Debug.Log($"[平均分配] 每人获得: {perPersonReward.GetShortDescription()}");
        }
        
        // 应用奖励到每个角色
        foreach (var character in aliveCharacters)
        {
            // 应用基础平均奖励
            ApplyRewardToCharacter(character, perPersonReward);
            
            // 记录分配信息
            if (logDistributionDetails)
            {
                Debug.Log($"[平均分配] {character.name} 获得平均奖励");
            }
        }
        
        // 显示分配总结
        if (logRewards)
        {
            Debug.Log($"[平均分配完成] {aliveCharacters.Count}个角色平均分配了奖励");
        }
    }
    
    /// <summary>
    /// 计算平均奖励
    /// </summary>
    private RewardAttributes CalculateEqualReward(RewardAttributes totalRewards, int numberOfCharacters)
    {
        if (numberOfCharacters <= 0) return new RewardAttributes();
        
        // 计算每个属性的平均值
        RewardAttributes equalReward = new RewardAttributes
        {
            strengthBonus = DivideAndRound(totalRewards.strengthBonus, numberOfCharacters),
            agilityBonus = DivideAndRound(totalRewards.agilityBonus, numberOfCharacters),
            intelligenceBonus = DivideAndRound(totalRewards.intelligenceBonus, numberOfCharacters),
            healthBonus = DivideAndRound(totalRewards.healthBonus, numberOfCharacters),
            critChanceBonus = DivideAndRound(totalRewards.critChanceBonus, numberOfCharacters),
            experienceBonus = DivideAndRound(totalRewards.experienceBonus, numberOfCharacters)
        };
        
        // 确保最小奖励
        if (ensureMinimumReward)
        {
            equalReward.experienceBonus = Mathf.Max(minimumExperience, equalReward.experienceBonus);
        }
        
        // 技能解锁随机分配给某个角色
        if (totalRewards.skillUnlocks.Count > 0)
        {
            // 随机选择一个技能解锁分配给某个角色
            // 在实际分配时，每个角色会随机获得一个技能（如果有的话）
        }
        
        return equalReward;
    }
    
    // ===== 智能分配 =====
    
    /// <summary>
    /// 智能分配（基于智力比例）
    /// </summary>
    private void DistributeSmartly(List<Character> party, RewardAttributes totalRewards)
{
    List<Character> aliveCharacters = GetAliveCharacters(party);
    
    if (aliveCharacters.Count == 0)
    {
        Debug.LogWarning("[奖励分配] 没有存活的角色可以分配奖励");
        return;
    }
    
    // 计算总智力
    int totalIntelligence = aliveCharacters.Sum(c => c.Intelligence);
    
    if (logDistributionDetails)
    {
        Debug.Log($"[智能分配] 开始分配，存活角色数: {aliveCharacters.Count}");
        Debug.Log($"[智能分配] 总智力: {totalIntelligence}");
        Debug.Log($"[智能分配] 总奖励: {totalRewards.GetShortDescription()}");
    }
    
    // 为每个角色计算个性化奖励
    foreach (var character in aliveCharacters)
    {
        // 计算智力比例
        float intelligenceRatio = totalIntelligence > 0 ? 
            (float)character.Intelligence / totalIntelligence : 1.0f / aliveCharacters.Count;
        
        // 计算基础分配比例
        float baseRatio = 1.0f / aliveCharacters.Count;
        
        // 最终分配比例
        float finalRatio = intelligenceGetsBonus ? 
            (baseRatio * 0.6f + intelligenceRatio * 0.4f) : baseRatio;
        
        // 创建个性化奖励（不包含技能解锁）
        RewardAttributes personalReward = CreatePersonalizedReward(totalRewards, finalRatio, character, false); // 添加false参数
        
        // 应用奖励
        ApplyRewardToCharacter(character, personalReward);
    }
    
    // 单独处理技能解锁（避免重复）
    ProcessSkillUnlocksSeparately(aliveCharacters, totalRewards.skillUnlocks);
    
    if (logRewards)
    {
        Debug.Log($"[智能分配完成] 基于智力比例分配奖励");
    }
}

/// <summary>
/// 单独处理技能解锁
/// </summary>
private void ProcessSkillUnlocksSeparately(List<Character> characters, List<SkillType> skillUnlocks)
{
    if (skillUnlocks == null || skillUnlocks.Count == 0) return;
    
    // 去重：移除已经拥有的技能
    if (BattleManager.Instance != null)
    {
        skillUnlocks.RemoveAll(skill => BattleManager.Instance.playerAvailableSkills.Contains(skill));
    }
    
    if (skillUnlocks.Count == 0) return;
    
    // 随机分配技能解锁
    foreach (var skill in skillUnlocks)
    {
        // 随机选择一个角色
        Character randomCharacter = characters[Random.Range(0, characters.Count)];
        
        // 检查是否为玩家角色，通过BattleManager解锁
        if (BattleManager.Instance != null)
        {
            // 解锁玩家技能
            BattleManager.Instance.UnlockPlayerSkill(skill);
            
            if (logDistributionDetails)
            {
                Debug.Log($"[技能解锁] {randomCharacter.name} 解锁了技能: {SkillSystem.GetSkillName(skill)}");
            }
        }
        else
        {
            Debug.LogWarning("[技能解锁] BattleManager.Instance 为空");
        }
    }
}
    
    // ===== 专注分配 =====
    
    /// <summary>
    /// 专注分配（奖励给智力最高的角色）
    /// </summary>
    private void DistributeToHighestIntelligence(List<Character> party, RewardAttributes totalRewards)
    {
        List<Character> aliveCharacters = GetAliveCharacters(party);
        
        if (aliveCharacters.Count == 0)
        {
            Debug.LogWarning("[奖励分配] 没有存活的角色可以分配奖励");
            return;
        }
        
        // 找到智力最高的角色
        Character highestIntelligenceCharacter = null;
        int highestIntelligence = -1;
        
        foreach (var character in aliveCharacters)
        {
            if (character.Intelligence > highestIntelligence)
            {
                highestIntelligence = character.Intelligence;
                highestIntelligenceCharacter = character;
            }
        }
        
        if (highestIntelligenceCharacter == null)
        {
            Debug.LogWarning("[专注分配] 未能找到智力最高的角色");
            DistributeEqually(party, totalRewards); // 回退到平均分配
            return;
        }
        
        if (logDistributionDetails)
        {
            Debug.Log($"[专注分配] 开始分配，存活角色数: {aliveCharacters.Count}");
            Debug.Log($"[专注分配] 智力最高角色: {highestIntelligenceCharacter.name} (智力{highestIntelligence})");
            Debug.Log($"[专注分配] 总奖励: {totalRewards.GetShortDescription()}");
        }
        
        // 奖励分配方案
        if (aliveCharacters.Count == 1)
        {
            // 只有一个角色，全部奖励给他
            ApplyRewardToCharacter(highestIntelligenceCharacter, totalRewards);
            
            if (logDistributionDetails)
            {
                Debug.Log($"[专注分配] 只有一个角色，获得全部奖励");
            }
        }
        else
        {
            // 多个角色：最高智力角色获得大部分奖励，其他角色获得少量奖励
            
            // 最高智力角色获得70%的奖励
            float mainRatio = 0.7f;
            RewardAttributes mainReward = CreatePersonalizedReward(totalRewards, mainRatio, highestIntelligenceCharacter);
            
            // 应用主要奖励
            ApplyRewardToCharacter(highestIntelligenceCharacter, mainReward);
            
            if (logDistributionDetails)
            {
                Debug.Log($"[专注分配] {highestIntelligenceCharacter.name} 获得主要奖励 ({mainRatio:P0})");
            }
            
            // 剩余30%的奖励给其他角色平均分配
            float remainingRatio = 1.0f - mainRatio;
            List<Character> otherCharacters = aliveCharacters
                .Where(c => c != highestIntelligenceCharacter)
                .ToList();
            
            if (otherCharacters.Count > 0)
            {
                float perOtherRatio = remainingRatio / otherCharacters.Count;
                
                foreach (var character in otherCharacters)
                {
                    RewardAttributes otherReward = CreatePersonalizedReward(totalRewards, perOtherRatio, character);
                    ApplyRewardToCharacter(character, otherReward);
                    
                    if (logDistributionDetails)
                    {
                        Debug.Log($"[专注分配] {character.name} 获得次要奖励 ({perOtherRatio:P1})");
                    }
                }
            }
        }
        
        // 技能解锁优先给最高智力角色
        if (totalRewards.skillUnlocks.Count > 0)
        {
            foreach (var skill in totalRewards.skillUnlocks)
            {
                if (!highestIntelligenceCharacter.GetComponent<ExtendedEnemyAI>()?.enemySkills.Contains(skill) == true)
                {
                    // 这里需要根据你的技能系统实现技能解锁
                    Debug.Log($"[专注分配] {highestIntelligenceCharacter.name} 解锁了技能: {SkillSystem.GetSkillName(skill)}");
                }
            }
        }
        
        if (logRewards)
        {
            Debug.Log($"[专注分配完成] 智力最高的 {highestIntelligenceCharacter.name} 获得了大部分奖励");
        }
    }
    
    // ===== 辅助方法 =====
    
    /// <summary>
    /// 获取存活角色列表
    /// </summary>
    private List<Character> GetAliveCharacters(List<Character> party)
    {
        List<Character> aliveCharacters = new List<Character>();
        
        foreach (var character in party)
        {
            if (character != null && character.IsAlive)
            {
                aliveCharacters.Add(character);
            }
        }
        
        return aliveCharacters;
    }
    
    /// <summary>
    /// 创建个性化奖励
    /// </summary>
    /// <summary>
    /// 创建个性化奖励
    /// </summary>
    private RewardAttributes CreatePersonalizedReward(RewardAttributes total, float ratio, Character character, bool includeSkillUnlocks = false)
    {
        RewardAttributes personal = new RewardAttributes
        {
            strengthBonus = Mathf.Max(minimumAttribute, Mathf.RoundToInt(total.strengthBonus * ratio)),
            agilityBonus = Mathf.Max(minimumAttribute, Mathf.RoundToInt(total.agilityBonus * ratio)),
            intelligenceBonus = Mathf.Max(minimumAttribute, Mathf.RoundToInt(total.intelligenceBonus * ratio * (intelligenceGetsBonus ? 1.2f : 1f))),
            healthBonus = Mathf.Max(minimumAttribute, Mathf.RoundToInt(total.healthBonus * ratio)),
            critChanceBonus = Mathf.Max(minimumAttribute, Mathf.RoundToInt(total.critChanceBonus * ratio)),
            experienceBonus = Mathf.Max(minimumExperience, Mathf.RoundToInt(total.experienceBonus * ratio))
        };
    
        // 只在需要时添加技能解锁
        if (includeSkillUnlocks && character.Intelligence > 15 && total.experienceBonus > 30 && Random.value < 0.3f)
        {
            List<SkillType> possibleSkills = GetPossibleSkillsForCharacter(character);
            if (possibleSkills.Count > 0)
            {
                SkillType randomSkill = possibleSkills[Random.Range(0, possibleSkills.Count)];
                if (!personal.skillUnlocks.Contains(randomSkill))
                {
                    personal.skillUnlocks.Add(randomSkill);
                }
            }
        }
    
        return personal;
    }
    /// <summary>
    /// 获取角色可能解锁的技能列表
    /// </summary>
    private List<SkillType> GetPossibleSkillsForCharacter(Character character)
    {
        List<SkillType> possibleSkills = new List<SkillType>();
    
        // 根据角色属性和当前已有技能推荐
        if (character.Intelligence > 20)
        {
            possibleSkills.Add(SkillType.AOE);
            possibleSkills.Add(SkillType.Ultimate);
        }
    
        if (character.Intelligence > 15)
        {
            possibleSkills.Add(SkillType.Heal);
            possibleSkills.Add(SkillType.Buff);
            possibleSkills.Add(SkillType.Debuff);
        }
    
        if (character.Strength > 18)
        {
            possibleSkills.Add(SkillType.HeavyAttack);
        }
    
        // 移除已拥有的技能
        if (BattleManager.Instance != null)
        {
            possibleSkills.RemoveAll(skill => BattleManager.Instance.playerAvailableSkills.Contains(skill));
        }
    
        return possibleSkills;
    }
    
    /// <summary>
    /// 分配技能解锁
    /// </summary>
    private void DistributeSkillUnlocks(List<Character> characters, List<SkillType> skillUnlocks)
    {
        if (skillUnlocks.Count == 0 || characters.Count == 0) return;
    
        // 随机分配技能解锁
        foreach (var skill in skillUnlocks)
        {
            // 随机选择一个角色
            Character randomCharacter = characters[Random.Range(0, characters.Count)];
        
            // 检查是否为玩家角色，通过BattleManager解锁
            if (BattleManager.Instance != null)
            {
                // 检查玩家是否已有该技能
                if (!BattleManager.Instance.playerAvailableSkills.Contains(skill))
                {
                    // 解锁玩家技能
                    BattleManager.Instance.UnlockPlayerSkill(skill);
                
                    if (logDistributionDetails)
                    {
                        Debug.Log($"[技能解锁] {randomCharacter.name} 解锁了技能: {SkillSystem.GetSkillName(skill)}");
                    }
                }
                else
                {
                    if (logDistributionDetails)
                    {
                        Debug.Log($"[技能解锁] {randomCharacter.name} 已经拥有技能: {SkillSystem.GetSkillName(skill)}");
                    }
                }
            }
            else
            {
                Debug.LogWarning("[技能解锁] BattleManager.Instance 为空");
            }
        }
    }
    
    /// <summary>
    /// 整数除法并四舍五入
    /// </summary>
    private int DivideAndRound(int value, int divisor)
    {
        if (divisor <= 0) return value;
        
        // 使用四舍五入，确保公平分配
        float result = (float)value / divisor;
        return Mathf.RoundToInt(result);
    }

    /// <summary>
    /// 应用奖励到角色
    /// </summary>
    public void ApplyRewardToCharacter(Character character, RewardAttributes reward)
    {
        if (!enableRewards || reward.IsEmpty || character == null) return;

        // 智力加成
        if (intelligenceAffectsRewards && character.Intelligence > 10)
        {
            reward = ApplyIntelligenceBonus(character, reward);
        }

        // 应用属性奖励，但不处理技能解锁
        character.ApplyReward(reward);

        // 技能解锁单独处理（不在角色奖励中处理）
        if (reward.skillUnlocks != null && reward.skillUnlocks.Count > 0)
        {
            Debug.LogWarning($"[奖励应用] 警告: {character.name} 的奖励中包含技能解锁，应该单独处理！");
        }

        if (logRewards)
        {
            Debug.Log($"[奖励应用] {character.name} 获得属性奖励");
        }
    }

    /// <summary>
    /// 应用智力加成到奖励
    /// </summary>
    private RewardAttributes ApplyIntelligenceBonus(Character character, RewardAttributes reward)
    {
        if (character.Intelligence <= 10) return reward;
        
        float bonusMultiplier = 1.0f + (character.Intelligence * intelligenceRewardMultiplier);
        
        RewardAttributes boostedReward = new RewardAttributes
        {
            strengthBonus = Mathf.RoundToInt(reward.strengthBonus * bonusMultiplier),
            agilityBonus = Mathf.RoundToInt(reward.agilityBonus * bonusMultiplier),
            intelligenceBonus = Mathf.RoundToInt(reward.intelligenceBonus * bonusMultiplier * 1.2f),
            healthBonus = Mathf.RoundToInt(reward.healthBonus * bonusMultiplier),
            critChanceBonus = Mathf.RoundToInt(reward.critChanceBonus * bonusMultiplier),
            experienceBonus = Mathf.RoundToInt(reward.experienceBonus * bonusMultiplier)
        };
        
        // 保留原有的技能解锁
        boostedReward.skillUnlocks = new List<SkillType>(reward.skillUnlocks);
        boostedReward.grantsLevelUp = reward.grantsLevelUp;
        
        if (logDistributionDetails && bonusMultiplier > 1.1f)
        {
            Debug.Log($"[智力加成] {character.name} 智力({character.Intelligence})加成: {bonusMultiplier:F2}倍");
        }
        
        return boostedReward;
    }
    
    // ===== 敌人奖励收集 =====
    
    private RewardAttributes CollectEnemyRewards(List<Character> enemyParty)
    {
        RewardAttributes total = new RewardAttributes();
        
        foreach (var enemy in enemyParty)
        {
            if (enemy != null && !enemy.IsAlive)
            {
                SimpleRewardConfig config = enemy.GetComponent<SimpleRewardConfig>();
                RewardAttributes reward = config != null ? 
                    config.GetReward() : GenerateDefaultReward(enemy);
                
                // 高智力敌人提供额外智力奖励
                if (enemy.Intelligence > 15)
                {
                    reward.intelligenceBonus += Mathf.RoundToInt(enemy.Intelligence * 0.3f);
                }
                
                total += reward;
                
                if (logRewards)
                {
                    Debug.Log($"[击败奖励] {enemy.name} (智力:{enemy.Intelligence}) -> {reward.GetShortDescription()}");
                }
            }
        }
        
        return total;
    }
    
    private RewardAttributes GenerateDefaultReward(Character enemy)
    {
        return new RewardAttributes
        {
            strengthBonus = Mathf.Max(1, enemy.BaseStrength / 10),
            agilityBonus = Mathf.Max(1, enemy.BaseAgility / 10),
            intelligenceBonus = Mathf.Max(1, enemy.Intelligence / 8),
            healthBonus = Mathf.Max(5, enemy.BaseMaxHealth / 20),
            experienceBonus = 10 + enemy.BaseStrength + enemy.BaseAgility + (enemy.Intelligence * 2)
        };
    }
    
    // ===== 工具方法 =====

    private void ShowRewardNotification(RewardAttributes reward)
    {
        string message = "获得战斗奖励！\n" + reward.GetDescription();
        Debug.Log(message);
    
        // 立即显示奖励信息
        if (UIManager.Instance != null)
        {
            UIManager.Instance.Log("=== 奖励详情 ===");
        
            // 逐行显示奖励，避免信息淹没
            if (reward.strengthBonus > 0) 
                UIManager.Instance.Log($"力量 +{reward.strengthBonus}");
            if (reward.agilityBonus > 0) 
                UIManager.Instance.Log($"敏捷 +{reward.agilityBonus}");
            if (reward.intelligenceBonus > 0) 
                UIManager.Instance.Log($"智力 +{reward.intelligenceBonus}");
            if (reward.healthBonus > 0) 
                UIManager.Instance.Log($"生命值 +{reward.healthBonus}");
            if (reward.experienceBonus > 0) 
                UIManager.Instance.Log($"经验值 +{reward.experienceBonus}");
        
            // 技能解锁特殊显示（但不在UI中立即解锁）
            if (reward.skillUnlocks.Count > 0)
            {
                // 只显示技能解锁信息，不在这里立即解锁
                foreach (var skill in reward.skillUnlocks)
                {
                    string skillName = SkillSystem.GetSkillName(skill);
                    UIManager.Instance.Log($" 解锁了技能: {skillName}");
                }
            }
        }
    }
}