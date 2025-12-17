using UnityEngine;

public static class AttributeCheck
{
    // ===== 物理攻击 =====
    
    /// <summary>
    /// 检查物理攻击是否命中（力量 vs 敏捷）
    /// </summary>
    public static bool DoesAttackHit(Character attacker, Character defender)
    {
        int hitChance = (attacker.Strength * 100) / (defender.Agility + 1);
        int roll = Random.Range(0, 100);
        bool result = roll < hitChance;
        
        Debug.Log($"[物理命中] {attacker.name}(力{attacker.Strength}) vs {defender.name}(敏{defender.Agility}) " +
                 $"命中率:{hitChance}% 骰子:{roll} 结果:{(result ? "命中" : "未命中")}");
        
        return result;
    }

    /// <summary>
    /// 计算物理伤害（基于力量）
    /// </summary>
    public static int CalculateDamage(Character attacker, Character defender)
    {
        int baseDamage = attacker.Strength + Random.Range(0, 5);
        int defense = defender.Agility + Random.Range(0, 5);
        int dmg = Mathf.Max(1, baseDamage - defense);
        
        if (Random.Range(0, 100) < attacker.CritChance) 
        {
            dmg *= 2;
            Debug.Log($"[暴击] {attacker.name} 触发了暴击！暴击率:{attacker.CritChance}%");
        }
        
        Debug.Log($"[物理伤害] {attacker.name}对{defender.name}造成{dmg}点伤害 (基础{baseDamage}-防御{defense})");
        return dmg;
    }

    // ===== 技能系统 =====
    
    /// <summary>
    /// 检查技能是否命中（智力 vs 敏捷）
    /// </summary>
    public static bool DoesSkillHit(Character attacker, Character defender, SkillType skillType)
    {
        float baseHitChance = GetBaseHitChanceBySkill(skillType);
        float intelligenceBonus = attacker.Intelligence * 0.5f;
        float agilityPenalty = defender.Agility * 0.5f;
        float finalHitChance = Mathf.Clamp(baseHitChance + intelligenceBonus - agilityPenalty, 10f, 95f);
        
        bool result = Random.Range(0, 100) < finalHitChance;
        
        Debug.Log($"[技能命中] {skillType} - {attacker.name}(智{attacker.Intelligence}) vs {defender.name}(敏{defender.Agility}) " +
                 $"基础:{baseHitChance}% +智:{intelligenceBonus}% -敏:{agilityPenalty}% = {finalHitChance}% " +
                 $"结果:{(result ? "命中" : "未命中")}");
        
        return result;
    }
    
    /// <summary>
    /// 获取不同技能的基础命中率
    /// </summary>
    private static float GetBaseHitChanceBySkill(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.NormalAttack => 90f,
            SkillType.HeavyAttack => 70f,
            SkillType.Heal or SkillType.Buff => 100f,
            SkillType.Debuff => 80f,
            SkillType.AOE => 85f,
            SkillType.Ultimate => 60f,
            _ => 80f
        };
    }

    /// <summary>
    /// 计算技能伤害（智力影响魔法技能）
    /// </summary>
    public static int CalculateSkillDamage(Character attacker, Character defender, SkillType skillType)
    {
        bool isMagicSkill = IsMagicSkill(skillType);
        int baseDamage = isMagicSkill ? 
            attacker.Intelligence * 2 + Random.Range(0, 10) : 
            attacker.Strength * 2 + Random.Range(0, 5);
        
        int defense = isMagicSkill ? 
            defender.Intelligence / 2 + Random.Range(0, 3) : 
            defender.Agility + Random.Range(0, 5);
        
        int dmg = Mathf.Max(1, baseDamage - defense);
        dmg = ApplySkillMultiplier(dmg, skillType);
        
        if (isMagicSkill && Random.Range(0, 100) < (attacker.Intelligence / 2))
        {
            dmg *= 2;
            Debug.Log($"[魔法暴击] {attacker.name} 的魔法技能触发了暴击！");
        }
        
        Debug.Log($"[技能伤害] {skillType} - {attacker.name}对{defender.name}造成{dmg}点伤害 " +
                 $"类型:{(isMagicSkill ? "魔法" : "物理")} 基础{baseDamage}-防御{defense}");
        
        return dmg;
    }
    
    /// <summary>
    /// 判断是否为魔法技能
    /// </summary>
    private static bool IsMagicSkill(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.Heal or SkillType.Buff or SkillType.Debuff or SkillType.AOE or SkillType.Ultimate => true,
            _ => false
        };
    }
    
    /// <summary>
    /// 应用技能伤害倍率
    /// </summary>
    private static int ApplySkillMultiplier(int baseDamage, SkillType skillType)
    {
        return skillType switch
        {
            SkillType.HeavyAttack => (int)(baseDamage * 1.5f),
            SkillType.AOE => (int)(baseDamage * 0.7f),
            SkillType.Ultimate => baseDamage * 2,
            _ => baseDamage
        };
    }

    /// <summary>
    /// 计算治疗量（基于智力）
    /// </summary>
    public static int CalculateHealAmount(Character healer, Character target)
    {
        int baseHeal = healer.Intelligence * 3 + Random.Range(0, 15);
        float intelligenceBonus = 1.0f + (healer.Intelligence / 100f);
        int finalHeal = (int)(baseHeal * intelligenceBonus);
        
        if (healer == target) finalHeal = (int)(finalHeal * 1.2f);
        
        Debug.Log($"[治疗计算] {healer.name}治疗{target.name} {finalHeal}点 (基础{baseHeal}×智{intelligenceBonus:F2})");
        return finalHeal;
    }
    
    /// <summary>
    /// 计算状态效果命中率（基于智力）
    /// </summary>
    public static bool DoesStatusEffectHit(Character attacker, Character defender)
    {
        float baseChance = 70f;
        float intelligenceBonus = attacker.Intelligence * 0.8f;
        float resistance = defender.Intelligence * 0.6f;
        float finalChance = Mathf.Clamp(baseChance + intelligenceBonus - resistance, 20f, 95f);
        
        bool result = Random.Range(0, 100) < finalChance;
        
        Debug.Log($"[状态命中] {attacker.name}(智{attacker.Intelligence}) vs {defender.name}(智{defender.Intelligence}) " +
                 $"命中率:{finalChance}% 结果:{(result ? "生效" : "抵抗")}");
        
        return result;
    }
    
    /// <summary>
    /// 计算状态效果强度（基于智力）
    /// </summary>
    public static int CalculateStatusEffectStrength(Character attacker)
    {
        return 10 + attacker.Intelligence / 2;
    }
    
    // ===== 魔力消耗系统 =====
    
    /// <summary>
    /// 计算技能魔力消耗
    /// </summary>
    public static int CalculateManaCost(Character user, SkillType skillType)
    {
        int baseCost = GetBaseManaCost(skillType);
        
        // 应用智力减耗
        float multiplier = user.GetManaCostMultiplier();
        int finalCost = Mathf.Max(1, (int)(baseCost * multiplier));
        
        // 如果是物理技能，减少消耗
        if (!IsMagicSkill(skillType))
        {
            finalCost = Mathf.Max(1, finalCost / 2);
        }
        
        Debug.Log($"[魔力消耗] {user.name}的{skillType} 基础消耗:{baseCost} × 智力倍率{multiplier:F2} = {finalCost}点魔力");
        
        return finalCost;
    }
    
    /// <summary>
    /// 获取技能基础魔力消耗
    /// </summary>
    private static int GetBaseManaCost(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.NormalAttack => 0,      // 普通攻击不消耗魔力
            SkillType.HeavyAttack => 5,       // 重击消耗5点
            SkillType.Heal => 8,              // 治疗消耗8点
            SkillType.Buff => 6,              // 增益消耗6点
            SkillType.Debuff => 6,            // 减益消耗6点
            SkillType.AOE => 15,              // AOE消耗15点
            SkillType.Ultimate => 25,         // 终极技能消耗25点
            _ => 5
        };
    }
    
    /// <summary>
    /// 检查是否有足够魔力释放技能
    /// </summary>
    public static bool HasEnoughMana(Character user, SkillType skillType)
    {
        int cost = CalculateManaCost(user, skillType);
        bool hasEnough = user.CurrentMana >= cost;
        
        if (!hasEnough)
        {
            Debug.Log($"[魔力不足] {user.name} 需要 {cost} 点魔力，但只有 {user.CurrentMana} 点");
        }
        
        return hasEnough;
    }
}