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

// 文件名: BossEnemyAI.cs
/// <summary>
/// BOSS敌人AI
/// </summary>
public class BossEnemyAI : EnemyStateMachine
{
    [Header("BOSS特殊设置")]
    [SerializeField] private bool hasSummonAbility = false; // 是否有召唤能力
    [SerializeField] private int summonThreshold = 50; // 召唤血量阈值
    [SerializeField] private bool hasEnrageAbility = true; // 是否有狂暴能力
    
    [Header("阶段技能")]
    [SerializeField] private SkillType phase1Skill = SkillType.NormalAttack;
    [SerializeField] private SkillType phase2Skill = SkillType.AOE;
    [SerializeField] private SkillType phase3Skill = SkillType.Ultimate;
    
    /// <summary>
    /// 初始化状态机（重写）
    /// </summary>
    public override void Initialize(Character character, BattleManager manager)
    {
        base.Initialize(character, manager);
        
        // BOSS有3个阶段
        maxPhases = 3;
        stateSequence = new List<EnemyStateType>
        {
            EnemyStateType.Aggressive,
            EnemyStateType.Special,
            EnemyStateType.Enraged
        };
        
        // BOSS拥有更多技能
        availableSkills = new List<SkillType>
        {
            SkillType.NormalAttack,
            SkillType.HeavyAttack,
            SkillType.AOE,
            SkillType.Debuff,
            SkillType.Ultimate
        };
        
        healthPercentageForNextPhase = 0.3f;
    }
    
    /// <summary>
    /// 检查阶段转换（重写）
    /// </summary>
    protected override void CheckPhaseTransition()
    {
        base.CheckPhaseTransition();
        
        // BOSS在每个阶段有不同的行为
        switch (currentPhase)
        {
            case 1:
                // 第一阶段：普通攻击为主
                break;
                
            case 2:
                // 第二阶段：开始使用范围技能
                if (!availableSkills.Contains(SkillType.AOE))
                {
                    availableSkills.Add(SkillType.AOE);
                }
                break;
                
            case 3:
                // 第三阶段：狂暴，使用终极技能
                if (!availableSkills.Contains(SkillType.Ultimate))
                {
                    availableSkills.Add(SkillType.Ultimate);
                }
                break;
        }
    }
    
    /// <summary>
    /// 获取当前状态下的技能（重写）
    /// </summary>
    public override SkillType GetSkill()
    {
        // 根据阶段选择技能
        switch (currentPhase)
        {
            case 1:
                return phase1Skill;
            case 2:
                return phase2Skill;
            case 3:
                return phase3Skill;
            default:
                return base.GetSkill();
        }
    }
}