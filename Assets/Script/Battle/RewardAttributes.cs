using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 奖励属性结构 - 包含智力奖励
/// </summary>
[System.Serializable]
public class RewardAttributes
{
    [Header("基础属性奖励")]
    public int strengthBonus = 0;        // 力量奖励
    public int agilityBonus = 0;         // 敏捷奖励
    public int intelligenceBonus = 0;  
    public int manaBonus = 0;
    public int healthBonus = 0;          // 生命值奖励
    public int critChanceBonus = 0;      // 暴击率奖励
    
    [Header("经验奖励")]
    public int experienceBonus = 0;      // 经验值奖励
    
    [Header("特殊奖励")]
    public List<SkillType> skillUnlocks = new List<SkillType>(); // 解锁的技能
    public bool grantsLevelUp = false;   // 是否直接升级
    
    /// <summary>
    /// 判断奖励是否为空（所有基础值都为0）
    /// </summary>
    public bool IsEmpty =>
        strengthBonus == 0 &&
        agilityBonus == 0 &&
        intelligenceBonus == 0 &&
        healthBonus == 0 &&
        manaBonus == 0 &&
        critChanceBonus == 0 &&
        experienceBonus == 0 &&
        skillUnlocks.Count == 0 &&
        !grantsLevelUp;

    /// <summary>
    /// 将两个奖励属性相加
    /// </summary>
    public static RewardAttributes operator +(RewardAttributes a, RewardAttributes b)
    {
        RewardAttributes result = new RewardAttributes
        {
            strengthBonus = a.strengthBonus + b.strengthBonus,
            agilityBonus = a.agilityBonus + b.agilityBonus,
            intelligenceBonus = a.intelligenceBonus + b.intelligenceBonus,
            healthBonus = a.healthBonus + b.healthBonus,
            critChanceBonus = a.critChanceBonus + b.critChanceBonus,
            experienceBonus = a.experienceBonus + b.experienceBonus,
            grantsLevelUp = a.grantsLevelUp || b.grantsLevelUp
        };
        
        // 合并技能解锁
        result.skillUnlocks.AddRange(a.skillUnlocks);
        foreach (var skill in b.skillUnlocks)
        {
            if (!result.skillUnlocks.Contains(skill))
            {
                result.skillUnlocks.Add(skill);
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// 获取奖励的文本描述
    /// </summary>
    public string GetDescription()
    {
        List<string> descriptions = new List<string>();
        
        // 基础属性
        if (strengthBonus != 0) descriptions.Add($"力量: +{strengthBonus}");
        if (agilityBonus != 0) descriptions.Add($"敏捷: +{agilityBonus}");
        if (intelligenceBonus != 0) descriptions.Add($"智力: +{intelligenceBonus}");
        if (healthBonus != 0) descriptions.Add($"生命值: +{healthBonus}");
        if (critChanceBonus != 0) descriptions.Add($"暴击率: +{critChanceBonus}%");
        if (experienceBonus != 0) descriptions.Add($"经验: +{experienceBonus}");
        
        // 特殊奖励
        if (skillUnlocks.Count > 0)
        {
            string skillList = "";
            foreach (var skill in skillUnlocks)
            {
                skillList += $"{SkillSystem.GetSkillName(skill)}, ";
            }
            skillList = skillList.TrimEnd(',', ' ');
            descriptions.Add($"解锁技能: {skillList}");
        }
        
        if (grantsLevelUp)
        {
            descriptions.Add("等级提升!");
        }
        
        return descriptions.Count > 0 ? string.Join("\n", descriptions) : "无奖励";
    }
    
    /// <summary>
    /// 获取简短描述（用于UI显示）
    /// </summary>
    public string GetShortDescription()
    {
        List<string> parts = new List<string>();
        
        if (strengthBonus > 0) parts.Add($"力+{strengthBonus}");
        if (agilityBonus > 0) parts.Add($"敏+{agilityBonus}");
        if (intelligenceBonus > 0) parts.Add($"智+{intelligenceBonus}");
        if (healthBonus > 0) parts.Add($"生+{healthBonus}");
        if (experienceBonus > 0) parts.Add($"经+{experienceBonus}");
        if (skillUnlocks.Count > 0) parts.Add($"技+{skillUnlocks.Count}");
        
        return parts.Count > 0 ? string.Join(" ", parts) : "无奖励";
    }
    
    
}