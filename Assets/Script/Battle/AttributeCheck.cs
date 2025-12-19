using UnityEngine;

/// <summary>
/// 属性检查系统
/// </summary>
public static class AttributeCheck
{
    // ===== 原有方法 =====
    
    /// <summary>
    /// 计算技能伤害
    /// </summary>
    public static int CalculateSkillDamage(Character attacker, Character defender, SkillType skillType)
    {
        int baseDamage = CalculateDamage(attacker, defender);

        switch (skillType)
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
    
    /// <summary>
    /// 计算伤害（考虑攻击Buff）
    /// </summary>
    public static int CalculateDamageWithBuffs(Character attacker, Character defender)
    {
        // 获取基础攻击力
        int baseStr = attacker.Strength;
        
        // 使用EffectiveStrength获取包含Buff的攻击力
        // 注意：Character类需要有EffectiveStrength属性
        if (attacker is Character character)
        {
            // 尝试通过反射获取EffectiveStrength属性
            try
            {
                var effectiveStrProperty = typeof(Character).GetProperty("EffectiveStrength");
                if (effectiveStrProperty != null)
                {
                    int effectiveStr = (int)effectiveStrProperty.GetValue(attacker);
                    
                    if (effectiveStr != baseStr)
                    {
                        float multiplier = (float)effectiveStr / baseStr;
                        int baseDamage = CalculateDamage(attacker, defender);
                        return Mathf.RoundToInt(baseDamage * multiplier);
                    }
                }
            }
            catch
            {
                // 如果出错，使用原始方法
            }
        }
        
        return CalculateDamage(attacker, defender);
    }
    
    /// <summary>
    /// 计算技能伤害（考虑攻击Buff）
    /// </summary>
    public static int CalculateSkillDamageWithBuffs(Character attacker, Character defender, SkillType skillType)
    {
        bool isMagicSkill = SkillSystem.IsMagicSkill(skillType);
        
        if (isMagicSkill)
        {
            // 魔法技能使用智力
            // 我们暂时不实现智力的Buff效果
            return CalculateSkillDamage(attacker, defender, skillType);
        }
        else
        {
            // 物理技能使用力量
            int baseStr = attacker.Strength;
            
            // 使用EffectiveStrength获取包含Buff的攻击力
            if (attacker is Character character)
            {
                try
                {
                    var effectiveStrProperty = typeof(Character).GetProperty("EffectiveStrength");
                    if (effectiveStrProperty != null)
                    {
                        int effectiveStr = (int)effectiveStrProperty.GetValue(attacker);
                        
                        if (effectiveStr != baseStr)
                        {
                            float multiplier = (float)effectiveStr / baseStr;
                            int baseDamage = CalculateSkillDamage(attacker, defender, skillType);
                            return Mathf.RoundToInt(baseDamage * multiplier);
                        }
                    }
                }
                catch
                {
                    // 如果出错，使用原始方法
                }
            }
            
            return CalculateSkillDamage(attacker, defender, skillType);
        }
    }
    
    // ===== 其他方法保持不变 =====
    
    /// <summary>
    /// 计算伤害
    /// </summary>
    public static int CalculateDamage(Character attacker, Character defender)
    {
        // 简化的伤害计算公式
        int damage = attacker.Strength * 2 - defender.Strength;
        damage = Mathf.Max(1, damage);
        
        // 暴击检查
        if (Random.Range(0, 100) < attacker.CritChance)
        {
            damage = (int)(damage * 1.5f);
            Debug.Log($"{attacker.name} 暴击！");
        }
        
        return damage;
    }
    
    /// <summary>
    /// 检查攻击是否命中
    /// </summary>
    public static bool DoesAttackHit(Character attacker, Character defender)
    {
        // 简化的命中计算公式
        float hitChance = 0.7f + (attacker.Agility - defender.Agility) * 0.01f;
        hitChance = Mathf.Clamp01(hitChance) + 0.1f;
        return Random.value <= hitChance;
    }
    
    /// <summary>
    /// 检查技能是否命中
    /// </summary>
    public static bool DoesSkillHit(Character attacker, Character defender, SkillType skillType)
    {
        // 简化：使用基础命中率
        float baseHitChance = skillType switch
        {
            SkillType.Ultimate => 0.6f,  // 终极技能命中率较低
            SkillType.AOE => 0.8f,       // AOE技能命中率较高
            _ => 0.7f                    // 其他技能
        };
        
        float hitChance = baseHitChance + (attacker.Agility - defender.Agility) * 0.01f;
        hitChance = Mathf.Clamp01(hitChance);
        return Random.value <= hitChance;
    }
    
    /// <summary>
    /// 检查状态效果是否命中
    /// </summary>
    public static bool DoesStatusEffectHit(Character attacker, Character defender)
    {
        // 简化：基础命中率 + 智力差影响
        float baseChance = 0.7f; // 70%基础命中
        int intDiff = attacker.Intelligence - defender.Intelligence;
        float diffBonus = intDiff * 0.01f; // 每点智力差异1%
        
        float finalChance = Mathf.Clamp01(baseChance + diffBonus) + 0.1f;
        return Random.value <= finalChance;
    }
    
    /// <summary>
    /// 计算治疗量
    /// </summary>
    public static int CalculateHealAmount(Character user, Character target)
    {
        // 基础治疗量 + 智力加成
        int baseHeal = 20;
        int intBonus = user.Intelligence * 3; // 每点智力增加3点治疗量
        return baseHeal + intBonus;
    }
    
    /// <summary>
    /// 计算状态效果强度
    /// </summary>
    public static int CalculateStatusEffectStrength(Character user)
    {
        // 基础值 + 智力加成
        int baseStrength = 20;
        int intBonus = user.Intelligence / 4; // 每4点智力增加1点效果
        
        return Mathf.Clamp(baseStrength + intBonus, 10, 40);
    }
    
    /// <summary>
    /// 检查是否有足够魔力
    /// </summary>
    public static bool HasEnoughMana(Character user, SkillType skillType)
    {
        if (user == null) return false;
        
        int manaCost = CalculateManaCost(user, skillType);
        return user.CurrentMana >= manaCost;
    }
    
    /// <summary>
    /// 计算魔力消耗
    /// </summary>
    public static int CalculateManaCost(Character user, SkillType skillType)
    {
        int baseCost = SkillSystem.GetBaseManaCost(skillType);
        
        if (user == null) return baseCost;
        
        // 智力减少魔力消耗
        float intReduction = user.Intelligence * 0.01f; // 每点智力减少1%消耗
        float multiplier = Mathf.Max(0.5f, 1.0f - intReduction); // 最低50%消耗
        
        return Mathf.Max(1, (int)(baseCost * multiplier));
    }
}