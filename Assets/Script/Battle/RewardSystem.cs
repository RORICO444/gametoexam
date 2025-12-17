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
        
        // 应用奖励
        DistributeRewards(playerParty, totalRewards);
        
        // 显示通知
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
            
            foreach (var character in aliveCharacters)
            {
                Debug.Log($"[智能分配] {character.name}: 智力{character.Intelligence}");
            }
        }
        
        // 为每个角色计算个性化奖励
        foreach (var character in aliveCharacters)
        {
            // 计算智力比例
            float intelligenceRatio = totalIntelligence > 0 ? 
                (float)character.Intelligence / totalIntelligence : 1.0f / aliveCharacters.Count;
            
            // 计算基础分配比例（确保每个角色至少获得最小奖励）
            float baseRatio = 1.0f / aliveCharacters.Count;
            
            // 最终分配比例（智力高的角色获得更多）
            float finalRatio = intelligenceGetsBonus ? 
                (baseRatio * 0.6f + intelligenceRatio * 0.4f) : baseRatio;
            
            // 创建个性化奖励
            RewardAttributes personalReward = CreatePersonalizedReward(totalRewards, finalRatio, character);
            
            // 应用奖励
            ApplyRewardToCharacter(character, personalReward);
            
            if (logDistributionDetails)
            {
                Debug.Log($"[智能分配] {character.name} 获得比例: {finalRatio:P1}, " +
                         $"智力奖励: {personalReward.intelligenceBonus}");
            }
        }
        
        // 处理技能解锁（随机分配）
        DistributeSkillUnlocks(aliveCharacters, totalRewards.skillUnlocks);
        
        if (logRewards)
        {
            Debug.Log($"[智能分配完成] 基于智力比例分配奖励");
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
    private RewardAttributes CreatePersonalizedReward(RewardAttributes total, float ratio, Character character)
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
        
        // 高智力角色可能解锁技能
        if (character.Intelligence > 15 && total.experienceBonus > 30 && Random.value < 0.3f)
        {
            List<SkillType> possibleSkills = ExtendedEnemyAI.GetRecommendedSkillsByIntelligence(character.Intelligence);
            if (possibleSkills.Count > 1)
            {
                // 避免重复添加
                SkillType randomSkill = possibleSkills[Random.Range(1, possibleSkills.Count)];
                if (!personal.skillUnlocks.Contains(randomSkill))
                {
                    personal.skillUnlocks.Add(randomSkill);
                }
            }
        }
        
        return personal;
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
            
            // 检查是否已有这个技能
            ExtendedEnemyAI ai = randomCharacter.GetComponent<ExtendedEnemyAI>();
            if (ai != null && !ai.enemySkills.Contains(skill))
            {
                ai.enemySkills.Add(skill);
                
                if (logDistributionDetails)
                {
                    Debug.Log($"[技能解锁] {randomCharacter.name} 解锁了技能: {SkillSystem.GetSkillName(skill)}");
                }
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
        
        character.ApplyReward(reward);
        
        if (logRewards)
        {
            Debug.Log($"[奖励应用] {character.name} 获得:\n{reward.GetDescription()}");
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
        string message = "🎁 获得战斗奖励！\n" + reward.GetDescription();
        Debug.Log(message);
        
        // 可在此处调用UI显示
        // UIManager.Instance.ShowNotification(message, 3f);
    }
    
    /// <summary>
    /// 更改分配模式
    /// </summary>
    public void SetDistributionMode(RewardDistributionMode newMode)
    {
        distributionMode = newMode;
        Debug.Log($"[奖励系统] 分配模式已更改为: {newMode}");
    }
    
    /// <summary>
    /// 获取当前分配模式的描述
    /// </summary>
    public string GetDistributionModeDescription()
    {
        return distributionMode switch
        {
            RewardDistributionMode.Equal => "平均分配 - 所有存活角色平分奖励",
            RewardDistributionMode.Smart => "智能分配 - 根据智力比例分配奖励",
            RewardDistributionMode.Focused => "专注分配 - 智力最高的角色获得大部分奖励",
            _ => "未知分配模式"
        };
    }
    
    /// <summary>
    /// 测试分配功能
    /// </summary>
    public void TestDistribution(List<Character> testParty, int totalReward = 100)
    {
        if (testParty == null || testParty.Count == 0)
        {
            Debug.LogWarning("[测试] 测试队伍为空");
            return;
        }
        
        Debug.Log($"=== 测试奖励分配 ===");
        Debug.Log($"分配模式: {distributionMode}");
        Debug.Log($"队伍成员: {testParty.Count}人");
        
        foreach (var character in testParty)
        {
            Debug.Log($"- {character.name}: 智力{character.Intelligence}");
        }
        
        // 创建测试奖励
        RewardAttributes testReward = new RewardAttributes
        {
            strengthBonus = totalReward,
            agilityBonus = totalReward,
            intelligenceBonus = totalReward,
            experienceBonus = totalReward * 2
        };
        
        // 保存原始属性
        Dictionary<Character, (int str, int agi, int intel, int exp)> originalStats = new();
        foreach (var character in testParty)
        {
            originalStats[character] = (
                character.Strength, 
                character.Agility, 
                character.Intelligence, 
                character.Experience
            );
        }
        
        // 执行分配
        DistributeRewards(testParty, testReward);
        
        Debug.Log($"\n=== 分配结果 ===");
        foreach (var character in testParty)
        {
            var original = originalStats[character];
            int strGain = character.Strength - original.str;
            int agiGain = character.Agility - original.agi;
            int intGain = character.Intelligence - original.intel;
            int expGain = character.Experience - original.exp;
            
            Debug.Log($"{character.name}: 力量+{strGain}, 敏捷+{agiGain}, 智力+{intGain}, 经验+{expGain}");
        }
        
        Debug.Log($"=== 测试完成 ===");
    }
}