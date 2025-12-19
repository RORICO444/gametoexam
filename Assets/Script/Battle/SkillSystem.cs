using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 技能系统 - 简化版（一次性Buff/Debuff）
/// </summary>
public static class SkillSystem
{
    // ===== 技能分类方法 =====
    
    /// <summary>
    /// 判断技能是否为魔法技能
    /// </summary>
    public static bool IsMagicSkill(SkillType skillType)
    {
        switch (skillType)
        {
            case SkillType.Heal:
            case SkillType.Buff:
            case SkillType.Debuff:
            case SkillType.AOE:
            case SkillType.Ultimate:
                return true;
            case SkillType.NormalAttack:
            case SkillType.HeavyAttack:
            default:
                return false;
        }
    }
    
    // ===== 原有的 ExecuteSkill 方法 =====
    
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
            // 使用有效攻击力（包含Buff）
            int dmg = AttributeCheck.CalculateDamage(user, target); // 暂时使用原有方法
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
        
        // 计算增益效果强度
        int buffStrength = CalculateBuffStrength(user);
        
        // 应用攻击Buff（永久生效直到被清除或战斗结束）
        target.ApplyAttackBuff(buffStrength);
        
        string intInfo = user.Intelligence > 20 ? 
            $"\n{user.name} 的高智力增强了增益效果！" : "";
        
        UIManager.Instance.Log($"{user.name} 使用【力量强化】，{target.name} 的攻击力提升了 {buffStrength}%！{intInfo}");
    }
    
    private static void ExecuteDebuff(Character user, Character target, BattleManager battleManager)
    {
        if (target == null) return;
        
        // 检查是否命中（智力对抗）
        if (AttributeCheck.DoesStatusEffectHit(user, target))
        {
            // 计算减益效果强度
            int debuffStrength = CalculateDebuffStrength(user, target);
            
            // 应用防御Debuff（永久生效直到被清除或战斗结束）
            target.ApplyDefenseBuff(-debuffStrength); // 使用负数表示降低
            
            string extraEffect = "";
            if (user.Intelligence > 20)
            {
                // 高智力额外降低速度
                int speedDebuff = Mathf.RoundToInt(debuffStrength * 0.5f);
                target.ApplySpeedBuff(-speedDebuff);
                extraEffect = $"\n同时降低了 {target.name} 的速度！";
            }
            
            UIManager.Instance.Log($"{user.name} 使用【虚弱诅咒】，{target.name} 的防御力降低了 {debuffStrength}%！{extraEffect}");
        }
        else
        {
            UIManager.Instance.Log($"{target.name} 抵抗了 {user.name} 的【虚弱诅咒】！");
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
            
            // 终极技能无视防御（包括防御Buff）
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
        }
        
        yield return new WaitForSeconds(0.5f);
    }
    
    // ===== 辅助方法 =====
    
    private static void ApplyDamageWithDefense(Character attacker, Character defender, int damage, 
                                              BattleManager battleManager, string skillName)
    {
        // 防御姿态（isDefeated）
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
    
    // ===== Buff/Debuff强度计算 =====
    
    /// <summary>
    /// 计算增益效果强度
    /// </summary>
    private static int CalculateBuffStrength(Character user)
    {
        // 基础值 + 智力影响
        int baseStrength = 20; // 基础提升20%
        int intelligenceBonus = Mathf.Min(user.Intelligence / 2, 30); // 每2点智力增加1%，最高30%
        
        return baseStrength + intelligenceBonus; // 20%-50%
    }
    
    /// <summary>
    /// 计算减益效果强度
    /// </summary>
    private static int CalculateDebuffStrength(Character user, Character target)
    {
        // 基础值
        int baseStrength = 25; // 基础降低25%
        
        // 施法者智力加成
        int casterBonus = Mathf.Min(user.Intelligence / 3, 20); // 每3点智力增加1%，最高20%
        
        // 目标智力抵抗
        int targetResistance = Mathf.Min(target.Intelligence / 5, 15); // 每5点智力减少1%，最高15%
        
        return Mathf.Max(15, baseStrength + casterBonus - targetResistance); // 最低15%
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
    /// 获取技能描述
    /// </summary>
    public static string GetSkillDescription(SkillType skillType, Character user = null)
    {
        string description = skillType switch
        {
            SkillType.NormalAttack => "基础物理攻击",
            SkillType.HeavyAttack => "强力物理攻击，伤害更高",
            SkillType.Heal => "恢复目标生命值，智力影响治疗量",
            SkillType.Buff => "提升目标攻击力，智力增强效果",
            SkillType.Debuff => "降低目标防御力，智力对抗命中",
            SkillType.AOE => "攻击所有敌人",
            SkillType.Ultimate => "毁灭性魔法打击，无视防御",
            _ => "未知技能"
        };
        
        // 如果有用户，显示魔力消耗
        if (user != null)
        {
            int manaCost = AttributeCheck.CalculateManaCost(user, skillType);
            description += $"\n魔力消耗: {manaCost}点";
        }
        
        return description;
    }
    
    /// <summary>
    /// 获取技能主要属性
    /// </summary>
    public static string GetSkillPrimaryAttribute(SkillType skillType)
    {
        return IsMagicSkill(skillType) ? "智力" : "力量";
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
     public static List<SkillType> GetRecommendedSkillsForCharacter(Character character)
    {
        List<SkillType> recommendedSkills = new List<SkillType>();
        
        // 普通攻击总是推荐
        recommendedSkills.Add(SkillType.NormalAttack);
        
        // 检查每个技能的属性要求和魔力消耗
        var allSkills = new SkillType[] 
        {
            SkillType.HeavyAttack,
            SkillType.Heal,
            SkillType.Buff,
            SkillType.Debuff,
            SkillType.AOE,
            SkillType.Ultimate
        };
        
        foreach (var skill in allSkills)
        {
            bool meetsRequirements = true;
            
            // 检查属性要求
            switch (skill)
            {
                case SkillType.HeavyAttack:
                    // 重击需要较高力量
                    if (character.Strength < 15)
                        meetsRequirements = false;
                    break;
                    
                case SkillType.Heal:
                case SkillType.Buff:
                case SkillType.Debuff:
                    // 魔法技能需要一定智力
                    if (character.Intelligence < 10)
                        meetsRequirements = false;
                    break;
                    
                case SkillType.AOE:
                    // AOE需要较高智力
                    if (character.Intelligence < 15)
                        meetsRequirements = false;
                    break;
                    
                case SkillType.Ultimate:
                    // 终极技能需要很高智力
                    if (character.Intelligence < 20)
                        meetsRequirements = false;
                    break;
            }
            
            // 检查魔力是否足够
            if (meetsRequirements)
            {
                bool hasEnoughMana = AttributeCheck.HasEnoughMana(character, skill);
                if (!hasEnoughMana)
                {
                    Debug.Log($"{character.name} 魔力不足，无法使用{GetSkillName(skill)}");
                }
                else
                {
                    recommendedSkills.Add(skill);
                }
            }
        }
        
        Debug.Log($"{character.name} 的推荐技能: {recommendedSkills.Count}个");
        foreach (var skill in recommendedSkills)
        {
            Debug.Log($"  - {GetSkillName(skill)}");
        }
        
        return recommendedSkills;
    }
}