using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌人状态类型
/// </summary>
public enum EnemyStateType
{
    Idle,           // 待机
    Aggressive,     // 攻击性
    Defensive,      // 防御性
    Special,        // 特殊状态
    Retreat,        // 撤退
    Enraged         // 狂暴状态
}

/// <summary>
/// 敌人技能类型
/// </summary>
public enum SkillType
{
    NormalAttack,   // 普通攻击
    HeavyAttack,    // 重击
    Heal,           // 治疗
    Buff,           // 增益
    Debuff,         // 减益
    AOE,            // 范围攻击
    Ultimate        // 终极技能
}

/// <summary>
/// 敌人状态机基类
/// </summary>
[System.Serializable]
public abstract class EnemyStateMachine : MonoBehaviour
{
    [Header("状态设置")]
    [SerializeField] protected EnemyStateType currentState = EnemyStateType.Idle;
    [SerializeField] protected List<EnemyStateType> stateSequence = new List<EnemyStateType>(); // 状态序列
    [SerializeField] protected int currentPhase = 1; // 当前阶段
    [SerializeField] protected int maxPhases = 3;    // 最大阶段
    
    [Header("状态转换条件")]
    [SerializeField] protected float healthPercentageForNextPhase = 0.5f; // 进入下一阶段的血量百分比
    [SerializeField] protected int turnsInCurrentState = 0; // 在当前状态的回合数
    
    [Header("技能配置")]
    [SerializeField] protected List<SkillType> availableSkills = new List<SkillType>();
    [SerializeField] protected float skillCooldown = 2f; // 技能冷却时间
    [SerializeField] protected Dictionary<SkillType, float> skillLastUsedTime = new Dictionary<SkillType, float>();
    
    protected Character enemyCharacter;
    protected BattleManager battleManager;
    
    // 状态事件
    public System.Action<EnemyStateType> OnStateChanged;
    public System.Action<int> OnPhaseChanged;
    
    /// <summary>
    /// 初始化状态机
    /// </summary>
    public virtual void Initialize(Character character, BattleManager manager)
    {
        enemyCharacter = character;
        battleManager = manager;
        
        // 初始化状态序列
        if (stateSequence.Count == 0)
        {
            stateSequence = new List<EnemyStateType>
            {
                EnemyStateType.Aggressive,
                EnemyStateType.Defensive,
                EnemyStateType.Enraged
            };
        }
        
        // 初始化可用技能
        if (availableSkills.Count == 0)
        {
            availableSkills = new List<SkillType>
            {
                SkillType.NormalAttack,
                SkillType.HeavyAttack
            };
        }
        
        // 初始化技能使用时间记录
        foreach (var skill in availableSkills)
        {
            skillLastUsedTime[skill] = 0f;
        }
        
        currentPhase = 1;
        currentState = stateSequence[0];
        turnsInCurrentState = 0;
        
        Debug.Log($"{enemyCharacter.name} 状态机初始化完成，当前状态: {currentState}");
    }
    
    /// <summary>
    /// 更新状态机（每回合调用）
    /// </summary>
    public virtual void UpdateStateMachine()
    {
        // 检查是否需要进入下一阶段
        CheckPhaseTransition();
        
        // 检查是否需要切换状态
        CheckStateTransition();
        
        // 更新在当前状态的回合数
        turnsInCurrentState++;
    }
    
    /// <summary>
    /// 检查阶段转换
    /// </summary>
    protected virtual void CheckPhaseTransition()
    {
        if (currentPhase >= maxPhases) return;
        
        float healthPercent = (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth;
        
        // 根据血量进入下一阶段
        if (healthPercent <= (1f - healthPercentageForNextPhase * currentPhase))
        {
            currentPhase++;
            
            // 根据阶段切换状态
            if (stateSequence.Count >= currentPhase)
            {
                EnemyStateType nextState = stateSequence[currentPhase - 1];
                ChangeState(nextState);
                
                // 触发阶段变化事件
                OnPhaseChanged?.Invoke(currentPhase);
                
                Debug.Log($"{enemyCharacter.name} 进入第 {currentPhase} 阶段，状态切换为: {nextState}");
            }
        }
    }
    
    /// <summary>
    /// 检查状态转换
    /// </summary>
    protected virtual void CheckStateTransition()
    {
        // 根据当前状态和条件切换状态
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                // 攻击性状态下，如果血量过低切换到防御状态
                if ((float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth < 0.3f)
                {
                    ChangeState(EnemyStateType.Defensive);
                }
                break;
                
            case EnemyStateType.Defensive:
                // 防御性状态下，如果血量恢复或一定回合后切换回攻击状态
                if (turnsInCurrentState >= 3 || 
                    (float)enemyCharacter.CurrentHealth / enemyCharacter.MaxHealth > 0.7f)
                {
                    ChangeState(EnemyStateType.Aggressive);
                }
                break;
                
            case EnemyStateType.Enraged:
                // 狂暴状态持续一定回合
                if (turnsInCurrentState >= 5)
                {
                    ChangeState(EnemyStateType.Aggressive);
                }
                break;
        }
    }
    
    /// <summary>
    /// 切换状态
    /// </summary>
    protected virtual void ChangeState(EnemyStateType newState)
    {
        EnemyStateType oldState = currentState;
        currentState = newState;
        turnsInCurrentState = 0;
        
        OnStateChanged?.Invoke(newState);
        
        Debug.Log($"{enemyCharacter.name} 状态变化: {oldState} -> {newState}");
    }
    
    /// <summary>
    /// 获取当前状态下的行动
    /// </summary>
    public virtual ActionType GetAction()
    {
        // 根据状态决定行动类型
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
            case EnemyStateType.Enraged:
                return ActionType.Attack;
                
            case EnemyStateType.Defensive:
                return ActionType.Defend;
                
            case EnemyStateType.Special:
                return ActionType.Skill;
                
            default:
                return ActionType.Attack;
        }
    }
    
    /// <summary>
    /// 获取当前状态下的技能
    /// </summary>
    public virtual SkillType GetSkill()
    {
        // 根据状态和冷却时间选择合适的技能
        List<SkillType> availableNow = new List<SkillType>();
        
        foreach (var skill in availableSkills)
        {
            if (CanUseSkill(skill))
            {
                availableNow.Add(skill);
            }
        }
        
        if (availableNow.Count == 0)
        {
            return SkillType.NormalAttack; // 默认普通攻击
        }
        
        // 根据状态选择技能
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                // 攻击性状态优先使用伤害技能
                if (availableNow.Contains(SkillType.HeavyAttack))
                    return SkillType.HeavyAttack;
                break;
                
            case EnemyStateType.Defensive:
                // 防御性状态优先使用治疗或增益技能
                if (availableNow.Contains(SkillType.Heal))
                    return SkillType.Heal;
                break;
                
            case EnemyStateType.Enraged:
                // 狂暴状态优先使用终极技能
                if (availableNow.Contains(SkillType.Ultimate))
                    return SkillType.Ultimate;
                break;
        }
        
        return availableNow[0]; // 返回第一个可用技能
    }
    
    /// <summary>
    /// 检查技能是否可用
    /// </summary>
    protected virtual bool CanUseSkill(SkillType skill)
    {
        if (!skillLastUsedTime.ContainsKey(skill))
            return true;
            
        float timeSinceLastUsed = Time.time - skillLastUsedTime[skill];
        return timeSinceLastUsed >= skillCooldown;
    }
    
    /// <summary>
    /// 记录技能使用时间
    /// </summary>
    public virtual void RecordSkillUse(SkillType skill)
    {
        skillLastUsedTime[skill] = Time.time;
    }
    
    /// <summary>
    /// 获取当前状态
    /// </summary>
    public EnemyStateType GetCurrentState()
    {
        return currentState;
    }
    
    /// <summary>
    /// 获取当前阶段
    /// </summary>
    public int GetCurrentPhase()
    {
        return currentPhase;
    }
    
    /// <summary>
    /// 获取状态描述
    /// </summary>
    public virtual string GetStateDescription()
    {
        switch (currentState)
        {
            case EnemyStateType.Aggressive:
                return "攻击性 - 优先使用高伤害技能";
            case EnemyStateType.Defensive:
                return "防御性 - 注重生存和恢复";
            case EnemyStateType.Enraged:
                return "狂暴 - 伤害大幅提高";
            case EnemyStateType.Special:
                return "特殊 - 使用特殊能力";
            default:
                return "待机";
        }
    }
}