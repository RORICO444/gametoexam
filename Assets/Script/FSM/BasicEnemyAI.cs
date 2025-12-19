// 文件名: BasicEnemyAI.cs

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 基础敌人AI
/// </summary>
public class BasicEnemyAI : EnemyStateMachine
{
    [Header("基础AI设置")]
    [SerializeField] private float aggressiveThreshold = 0.7f; // 攻击性阈值
    [SerializeField] private float defensiveThreshold = 0.3f; // 防御性阈值
    
    [Header("技能概率")]
    [SerializeField] private float normalAttackChance = 0.6f;
    [SerializeField] private float heavyAttackChance = 0.3f;
    [SerializeField] private float skillChance = 0.1f;
    
    /// <summary>
    /// 获取当前状态下的行动（重写）
    /// </summary>
    public override ActionType GetAction()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        // 根据血量和状态决定行动
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                // 攻击性状态下有概率使用技能
                if (Random.value < skillChance && availableSkills.Count > 1)
                {
                    return ActionType.Skill;
                }
                return ActionType.Attack;
                
            case EnemyStateType.Defensive:
                // 防御性状态下有概率防御
                if (healthPercent < 0.5f && Random.value < 0.7f)
                {
                    return ActionType.Defend;
                }
                return ActionType.Attack;
                
            case EnemyStateType.Enraged:
                // 狂暴状态下优先攻击
                return ActionType.Attack;
                
            default:
                return base.GetAction();
        }
    }
    
    /// <summary>
    /// 检查状态转换（重写）
    /// </summary>
    protected override void CheckStateTransition()
    {
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        switch (currentState)
        {
            case EnemyStateType.Idle:
                // 从待机状态进入攻击状态
                ChangeState(EnemyStateType.Aggressive);
                break;
                
            case EnemyStateType.Aggressive:
                // 攻击性状态下，血量低于阈值进入防御状态
                if (healthPercent < defensiveThreshold)
                {
                    ChangeState(EnemyStateType.Defensive);
                }
                break;
                
            case EnemyStateType.Defensive:
                // 防御性状态下，血量恢复后返回攻击状态
                if (healthPercent > aggressiveThreshold && turnsInCurrentState >= 2)
                {
                    ChangeState(EnemyStateType.Aggressive);
                }
                // 如果血量极低且是最后阶段，进入狂暴状态
                else if (healthPercent < 0.2f && currentPhase == maxPhases)
                {
                    ChangeState(EnemyStateType.Enraged);
                }
                break;
        }
        
        base.CheckStateTransition();
    }
    
    /// <summary>
    /// 获取当前状态下的技能（重写）
    /// </summary>
    public override SkillType GetSkill()
    {
        // 根据概率选择技能
        float rand = Random.value;
        
        if (availableSkills.Contains(SkillType.HeavyAttack) && rand < heavyAttackChance)
        {
            return SkillType.HeavyAttack;
        }
        else if (availableSkills.Contains(SkillType.Heal) && 
                (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth < 0.5f)
        {
            return SkillType.Heal;
        }
        
        return SkillType.NormalAttack;
    }
}