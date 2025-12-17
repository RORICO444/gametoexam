using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 技能系统 - 魔力消耗版
/// </summary>
public static class SkillSystem
{
    /// <summary>
    /// 执行技能效果（检查魔力消耗）
    /// </summary>
    public static IEnumerator ExecuteSkill(
        Character user, 
        Character target, 
        SkillType skillType, 
        BattleManager battleManager,
        bool isPlayerAction = false)
    {
        if (user == null || battleManager == null)
        {
            Debug.LogError("技能执行参数错误");
            yield break;
        }
        
        string skillName = GetSkillName(skillType);
        
        // 检查魔力是否足够
        if (!AttributeCheck.HasEnoughMana(user, skillType))
        {
            UIManager.Instance.Log($"{user.name} 魔力不足，无法使用【{skillName}】！");
            yield break;
        }
        
        // 消耗魔力
        int manaCost = AttributeCheck.CalculateManaCost(user, skillType);
        bool manaConsumed = user.ConsumeMana(manaCost);
        
        if (!manaConsumed)
        {
            UIManager.Instance.Log($"{user.name} 魔力消耗失败，技能取消！");
            yield break;
        }
        
        // 玩家行动提示
        if (isPlayerAction)
        {
            UIManager.Instance.Log($"{user.name} 消耗 {manaCost} 点魔力，准备使用【{skillName}】...");
            yield return new WaitForSeconds(0.3f);
        }
        
        // 根据技能类型执行
        switch (skillType)
        {
            case SkillType.NormalAttack:
                ExecuteNormalAttack(user, target, battleManager);
                break;
                
            case SkillType.HeavyAttack:
                ExecuteHeavyAttack(user, target, battleManager);
                break;
                
            case SkillType.Heal:
                ExecuteHeal(user, target, battleManager);
                break;
                
            case SkillType.Buff:
                ExecuteBuff(user, target, battleManager);
                break;
                
            case SkillType.Debuff:
                ExecuteDebuff(user, target, battleManager);
                break;
                
            case SkillType.AOE:
                ExecuteAOESkill(user, battleManager);
                break;
                
            case SkillType.Ultimate:
                yield return ExecuteUltimateSkill(user, target, battleManager);
                break;
        }
        
        yield return new WaitForSeconds(0.5f);
    }
    
    // ===== 具体技能实现 =====
    
    private static void ExecuteNormalAttack(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) return;
        
        if (AttributeCheck.DoesAttackHit(user, target))
        {
            int dmg = AttributeCheck.CalculateDamage(user, target);
            ApplyDamageWithDefense(user, target, dmg, battleManager, "普通攻击");
        }
        else
        {
            UIManager.Instance.Log($"{user.name} 的攻击被 {target.name} 闪避！");
        }
    }
    
    private static void ExecuteHeavyAttack(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) return;
        
        if (AttributeCheck.DoesSkillHit(user, target, SkillType.HeavyAttack))
        {
            int dmg = AttributeCheck.CalculateSkillDamage(user, target, SkillType.HeavyAttack);
            ApplyDamageWithDefense(user, target, dmg, battleManager, "重击");
        }
        else
        {
            UIManager.Instance.Log($"{user.name} 的【重击】被 {target.name} 闪避！");
        }
    }
    
    private static void ExecuteHeal(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) return;
        
        int healAmount = AttributeCheck.CalculateHealAmount(user, target);
        target.Heal(healAmount);
        
        string intBonus = $" (智力加成: {user.Intelligence * 3}%)";
        UIManager.Instance.Log($"{user.name} 使用【治疗术】为 {target.name} 恢复了 {healAmount} 点生命值！{intBonus}");
    }
    
    private static void ExecuteBuff(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) target = user;
        
        int buffStrength = AttributeCheck.CalculateStatusEffectStrength(user);
        UIManager.Instance.Log($"{user.name} 使用【力量强化】，{target.name} 的攻击力提升了 {buffStrength} 点！");
        
        // 这里可以添加实际的buff实现
        // target.AddBuff("AttackUp", buffStrength, 3);
    }
    
    private static void ExecuteDebuff(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) return;
        
        if (AttributeCheck.DoesStatusEffectHit(user, target))
        {
            int debuffStrength = AttributeCheck.CalculateStatusEffectStrength(user);
            UIManager.Instance.Log($"{user.name} 使用【虚弱诅咒】，{target.name} 的防御力降低了 {debuffStrength} 点！");
            
            if (user.Intelligence > 20)
            {
                UIManager.Instance.Log($"{user.name} 的高智力增强了诅咒效果！");
            }
        }
        else
        {
            UIManager.Instance.Log($"{target.name} 抵抗了 {user.name} 的【虚弱诅咒】！");
            
            if (target.Intelligence > 15)
            {
                UIManager.Instance.Log($"{target.name} 的高智力提供了强大的魔法抗性！");
            }
        }
    }
    
    private static void ExecuteAOESkill(Character user, BattleManager battleManager)
    {
        List<Character> enemies = battleManager.GetEnemyParty();
        if (enemies == null || enemies.Count == 0) return;
        
        int hitCount = 0;
        int totalDamage = 0;
        
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.IsAlive && 
                AttributeCheck.DoesSkillHit(user, enemy, SkillType.AOE))
            {
                int dmg = AttributeCheck.CalculateSkillDamage(user, enemy, SkillType.AOE);
                enemy.TakeDamage(dmg);
                
                hitCount++;
                totalDamage += dmg;
            }
        }
        
        string intInfo = user.Intelligence > 15 ? 
            $"\n{user.name} 的高智力扩大了魔法范围！" : "";
        
        UIManager.Instance.Log($"{user.name} 使用【范围打击】，对 {hitCount} 个敌人造成总计 {totalDamage} 点魔法伤害！{intInfo}");
    }
    
    private static IEnumerator ExecuteUltimateSkill(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) yield break;
        
        UIManager.Instance.Log($"{user.name} 正在凝聚强大的魔法能量...");
        yield return new WaitForSeconds(0.5f);
        
        if (AttributeCheck.DoesSkillHit(user, target, SkillType.Ultimate))
        {
            int dmg = AttributeCheck.CalculateSkillDamage(user, target, SkillType.Ultimate);
            
            // 终极技能无视防御
            if (target.isDefeated)
            {
                target.isDefeated = false;
                UIManager.Instance.Log($"{target.name} 的防御被终极技能穿透！");
            }
            
            target.TakeDamage(dmg);
            
            string intBonus = user.Intelligence > 25 ? 
                $"\n{user.name} 的极高智力造成了毁灭性的魔法打击！" :
                $"\n{user.name} 的智力({user.Intelligence})增强了魔法威力！";
            
            UIManager.Instance.Log($"{user.name} 发动【终极技】！对 {target.name} 造成 {dmg} 点毁灭性魔法伤害！{intBonus}");
            
            if (!target.IsAlive)
            {
                UIManager.Instance.Log($"{target.name} 被魔法能量彻底摧毁！");
            }
        }
        else
        {
            UIManager.Instance.Log($"{user.name} 的【终极技】被 {target.name} 的魔法护盾抵消！");
            
            if (target.Intelligence > 20)
            {
                UIManager.Instance.Log($"{target.name} 的高智力创造了强大的魔法护盾！");
            }
        }
        
        yield return new WaitForSeconds(0.5f);
    }
    
    // ===== 辅助方法 =====
    
    private static void ApplyDamageWithDefense(Character attacker, Character defender, int damage, 
                                              BattleManager battleManager, string skillName)
    {
        if (defender.isDefeated)
        {
            damage /= 2;
            defender.isDefeated = false;
            UIManager.Instance.Log($"{defender.name} 的防御减少了伤害！");
        }
        
        defender.TakeDamage(damage);
        
        string logMessage = skillName == "普通攻击" ? 
            $"{attacker.name} 对 {defender.name} 造成 {damage} 点伤害！" :
            $"{attacker.name} 使用【{skillName}】对 {defender.name} 造成 {damage} 点伤害！";
        
        UIManager.Instance.Log(logMessage);
        
        if (!defender.IsAlive)
        {
            UIManager.Instance.Log($"{defender.name} 已经倒下！");
        }
    }
    
    // ===== 公共方法 =====
    
    /// <summary>
    /// 获取技能名称
    /// </summary>
    public static string GetSkillName(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.NormalAttack => "普通攻击",
            SkillType.HeavyAttack => "重击",
            SkillType.Heal => "治疗术",
            SkillType.Buff => "力量强化",
            SkillType.Debuff => "虚弱诅咒",
            SkillType.AOE => "范围打击",
            SkillType.Ultimate => "终极技",
            _ => "攻击"
        };
    }
    
    /// <summary>
    /// 获取技能描述（包含魔力消耗）
    /// </summary>
    public static string GetSkillDescription(SkillType skillType, Character user = null)
    {
        string description = skillType switch
        {
            SkillType.NormalAttack => "基础物理攻击\n伤害: 力量 × 1\n命中: 力量 vs 敏捷",
            SkillType.HeavyAttack => "强力物理攻击\n伤害: 力量 × 1.5\n命中: 力量 vs 敏捷",
            SkillType.Heal => "恢复目标生命值\n治疗量: 智力 × 3\n必中技能",
            SkillType.Buff => "提升目标攻击力\n效果: 智力影响强度\n命中: 智力 vs 智力",
            SkillType.Debuff => "降低目标防御力\n效果: 智力影响强度\n命中: 智力 vs 智力",
            SkillType.AOE => "攻击所有敌人\n伤害: 智力 × 1.4(分摊)\n命中: 智力 vs 敏捷",
            SkillType.Ultimate => "毁灭性魔法打击\n伤害: 智力 × 4\n命中: 智力 vs 敏捷(较低)",
            _ => "未知技能"
        };
        
        // 如果有用户，显示魔力消耗
        if (user != null)
        {
            int manaCost = AttributeCheck.CalculateManaCost(user, skillType);
            description += $"\n魔力消耗: {manaCost}点";
            
            // 显示当前魔力是否足够
            if (AttributeCheck.HasEnoughMana(user, skillType))
            {
                description += " ✓";
            }
            else
            {
                description += " ✗";
            }
        }
        
        return description;
    }
    
    /// <summary>
    /// 判断技能是否为魔法技能
    /// </summary>
    public static bool IsMagicSkill(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.Heal or SkillType.Buff or SkillType.Debuff or SkillType.AOE or SkillType.Ultimate => true,
            _ => false
        };
    }
    
    /// <summary>
    /// 获取技能主要属性
    /// </summary>
    public static string GetSkillPrimaryAttribute(SkillType skillType)
    {
        return IsMagicSkill(skillType) ? "智力" : "力量";
    }
    
    /// <summary>
    /// 获取角色推荐技能（基于属性和当前魔力）
    /// </summary>
    public static List<SkillType> GetRecommendedSkillsForCharacter(Character character)
    {
        List<SkillType> recommended = new List<SkillType> { SkillType.NormalAttack };
        
        // 检查每个技能的魔力消耗
        var allSkills = new SkillType[] {
            SkillType.HeavyAttack, SkillType.Heal, SkillType.Buff,
            SkillType.Debuff, SkillType.AOE, SkillType.Ultimate
        };
        
        foreach (var skill in allSkills)
        {
            // 检查属性要求
            bool meetsAttribute = true;
            if (skill == SkillType.AOE || skill == SkillType.Ultimate)
            {
                meetsAttribute = character.Intelligence > 15;
            }
            else if (skill == SkillType.HeavyAttack)
            {
                meetsAttribute = character.Strength > 18;
            }
            
            // 检查魔力是否足够
            bool hasEnoughMana = AttributeCheck.HasEnoughMana(character, skill);
            
            if (meetsAttribute && hasEnoughMana)
            {
                recommended.Add(skill);
            }
        }
        
        return recommended;
    }
    
    /// <summary>
    /// 获取技能魔力消耗（静态，无角色加成）
    /// </summary>
    public static int GetBaseManaCost(SkillType skillType)
    {
        return skillType switch
        {
            SkillType.NormalAttack => 0,
            SkillType.HeavyAttack => 5,
            SkillType.Heal => 8,
            SkillType.Buff => 6,
            SkillType.Debuff => 6,
            SkillType.AOE => 15,
            SkillType.Ultimate => 25,
            _ => 5
        };
    }
}