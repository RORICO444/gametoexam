using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

[RequireComponent(typeof(CanvasGroup))]
public class Character : MonoBehaviour
{
    [Header("基础数据")]
    [SerializeField] private CharacterStats stats;

    [field: Header("运行时状态")]
    public int CurrentHealth { get; set; }
    public bool IsAlive
    {
        get => CurrentHealth > 0;
        set => throw new System.NotImplementedException();
    }

    public bool isDefeated = false;
    
    [Header("Buff/Debuff效果")]
    [SerializeField] private int attackBuff = 0;
    [SerializeField] private int defenseBuff = 0;
    [SerializeField] private int speedBuff = 0;
    
    [Header("魔力系统")]
    [SerializeField] private int maxMana;
    [SerializeField] public int currentMana;
    
    [SerializeField] public int experience = 0;
    [SerializeField] public int level = 1;
    
    [Header("属性加成")]
    [SerializeField] private int _bonusStrength = 0;
    [SerializeField] private int _bonusAgility = 0;
    [SerializeField] private int _bonusIntelligence = 0;
    [SerializeField] private int _bonusMaxHealth = 0;
    [SerializeField] private int _bonusMaxMana = 0;
    [SerializeField] private int _bonusCritChance = 0;
    
    [Header("技能系统")]
    [SerializeField] private List<SkillType> unlockedSkills = new List<SkillType>();
    
    [Header("UI组件")]
    public Image PortraitImage;
    public Slider HealthBar;
    public Slider ManaBar;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI HpText;
    public TextMeshProUGUI ManaText;
    public TextMeshProUGUI StrengthText;
    public TextMeshProUGUI AgilityText;
    public TextMeshProUGUI IntelligenceText;
    public TextMeshProUGUI LevelText;
    public TextMeshProUGUI BuffText; // 显示Buff效果的文本

    [Header("保存系统")]
    [SerializeField] private bool loadFromSaveOnStart = true;

    private CanvasGroup canvasGroup;

    // 公共属性以访问私有字段
    public int bonusStrength { get => _bonusStrength; set => _bonusStrength = value; }
    public int bonusAgility { get => _bonusAgility; set => _bonusAgility = value; }
    public int bonusIntelligence { get => _bonusIntelligence; set => _bonusIntelligence = value; }
    public int bonusMaxHealth { get => _bonusMaxHealth; set => _bonusMaxHealth = value; }
    public int bonusMaxMana { get => _bonusMaxMana; set => _bonusMaxMana = value; }
    public int bonusCritChance { get => _bonusCritChance; set => _bonusCritChance = value; }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        
        // 检查是否需要从保存加载
        if (loadFromSaveOnStart)
        {
            // 延迟加载，确保SaveManager已初始化
            StartCoroutine(InitializeWithSaveCheck());
        }
        else
        {
            Initialize();
        }
    }

    /// <summary>
    /// 带保存检查的初始化
    /// </summary>
    private System.Collections.IEnumerator InitializeWithSaveCheck()
    {
        yield return null;
        LoadFromSave();
    }

    /// <summary>
    /// 初始化角色
    /// </summary>
    public void Initialize()
    {
        CurrentHealth = MaxHealth;
        currentMana = MaxMana;
        if (NameText) NameText.text = stats.characterName;
        if (PortraitImage) PortraitImage.sprite = stats.portrait;
        isDefeated = false;
        
        // 清空所有Buff效果
        ClearAllBuffs();
        
        // 初始化技能
        InitializeSkills();
        
        UpdateHealthUI();
        UpdateManaUI();
        UpdateAttributesUI();
        UpdateBuffUI();
        
        Debug.Log($"{stats.characterName} 初始化完成");
    }

    /// <summary>
    /// 初始化技能
    /// </summary>
    private void InitializeSkills()
    {
        // 清空技能列表（除了普通攻击）
        unlockedSkills.Clear();
        
        // 确保普通攻击总是已解锁
        if (!unlockedSkills.Contains(SkillType.NormalAttack))
        {
            unlockedSkills.Add(SkillType.NormalAttack);
        }
    }

    // ===== 属性获取器 =====
    
    public int BaseStrength => stats.strength;
    public int BaseAgility => stats.agility;
    public int BaseIntelligence => stats.intelligence;
    public int BaseMaxHealth => stats.maxHealth;
    public int BaseMaxMana => stats.intelligence * 2;
    public int BaseCritChance => stats.critChance;
    
    public int Strength => stats.strength + bonusStrength;
    public int Agility => stats.agility + bonusAgility;
    public int Intelligence => stats.intelligence + bonusIntelligence;
    public int MaxHealth
    {
        get => stats.maxHealth + bonusMaxHealth;
        set => throw new System.NotImplementedException();
    }
    
    public int MaxMana
    {
        get => (stats.intelligence * 2) + bonusMaxMana + (level * 2);
        private set => maxMana = value;
    }
    
    public int CurrentMana
    {
        get => currentMana;
        set => currentMana = Mathf.Clamp(value, 0, MaxMana);
    }

    public int CritChance => Mathf.Clamp(stats.critChance + bonusCritChance, 0, 100);
    public int Experience => experience;
    public int Level => level;

    // ===== 魔力系统方法 =====
    
    /// <summary>
    /// 消耗魔力
    /// </summary>
    public bool ConsumeMana(int amount)
    {
        if (amount <= 0) return true;
        
        if (CurrentMana >= amount)
        {
            CurrentMana -= amount;
            UpdateManaUI();
            Debug.Log($"{stats.characterName} 消耗了 {amount} 点魔力，剩余 {CurrentMana}");
            return true;
        }
        
        Debug.Log($"{stats.characterName} 魔力不足！需要 {amount}，当前 {CurrentMana}");
        return false;
    }
    
    /// <summary>
    /// 恢复魔力
    /// </summary>
    public void RestoreMana(int amount)
    {
        if (amount <= 0) return;
        
        int oldMana = CurrentMana;
        CurrentMana += amount;
        UpdateManaUI();
        
        Debug.Log($"{stats.characterName} 恢复了 {CurrentMana - oldMana} 点魔力，当前 {CurrentMana}");
    }
    
    /// <summary>
    /// 每回合恢复魔力（基于智力）
    /// </summary>
    public void RestoreManaPerTurn()
    {
        int restoreAmount = Mathf.Max(1, Intelligence / 5);
        RestoreMana(restoreAmount);
        
        Debug.Log($"{stats.characterName} 本回合恢复 {restoreAmount} 点魔力（基于智力 {Intelligence}）");
    }
    
    /// <summary>
    /// 获取魔力消耗倍率（用于计算技能实际消耗）
    /// </summary>
    public float GetManaCostMultiplier()
    {
        float multiplier = 1.0f - (Intelligence * 0.005f);
        return Mathf.Clamp(multiplier, 0.5f, 1.0f);
    }

    // ===== 角色行为 =====
    
    /// <summary>
    /// 受到伤害
    /// </summary>
    public void TakeDamage(int dmg)
    {
        if (dmg <= 0) return;
        
        // 应用防御Buff/Debuff
        if (defenseBuff != 0)
        {
            float defenseMultiplier = DefenseMultiplier;
            dmg = Mathf.RoundToInt(dmg * defenseMultiplier);
            Debug.Log($"{stats.characterName} 防御效果: 伤害倍率{defenseMultiplier:F2}，调整后伤害{dmg}");
        }
        
        // 原有防御状态（isDefeated）
        if (isDefeated)
        {
            dmg /= 2;
            isDefeated = false;
            Debug.Log($"{stats.characterName} 防御姿态减少伤害！");
        }
        
        CurrentHealth = Mathf.Max(CurrentHealth - dmg, 0);
        UpdateHealthUI();
        
        if (CurrentHealth <= 0) Die();
    }
    
    /// <summary>
    /// 治疗
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0) return;
        
        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
        UpdateHealthUI();
    }
    
    /// <summary>
    /// 设置防御状态
    /// </summary>
    public void SetDefending(bool defending)
    {
        isDefeated = defending;
        UpdateBuffUI();
    }

    /// <summary>
    /// 更新生命值UI
    /// </summary>
    public void UpdateHealthUI()
    {
        if (HealthBar) 
        { 
            HealthBar.maxValue = MaxHealth; 
            HealthBar.value = CurrentHealth; 
        }
        if (HpText) HpText.text = $"{CurrentHealth}/{MaxHealth}";
    }
    
    /// <summary>
    /// 更新魔力UI
    /// </summary>
    public void UpdateManaUI()
    {
        if (ManaBar) 
        { 
            ManaBar.maxValue = MaxMana; 
            ManaBar.value = CurrentMana; 
        }
        if (ManaText) ManaText.text = $"{CurrentMana}/{MaxMana}";
    }
    
    /// <summary>
    /// 更新所有属性UI
    /// </summary>
    public void UpdateAttributesUI()
    {
        if (StrengthText) StrengthText.text = $"力量: {Strength}";
        if (AgilityText) AgilityText.text = $"敏捷: {Agility}";
        if (IntelligenceText) IntelligenceText.text = $"智力: {Intelligence}";
        if (LevelText) LevelText.text = $"等级: {Level}";
    }
    
    /// <summary>
    /// 更新Buff效果UI
    /// </summary>
    public void UpdateBuffUI()
    {
        if (BuffText)
        {
            string buffDesc = GetBuffDescription();
            BuffText.text = buffDesc;
            BuffText.gameObject.SetActive(buffDesc != "无效果");
        }
    }

    /// <summary>
    /// 角色死亡
    /// </summary>
    private void Die()
    {
        canvasGroup.alpha = 0.5f;
        Debug.Log($"{stats.characterName} 已倒下");
    }

    // ===== 奖励系统 =====
    
    /// <summary>
    /// 应用奖励
    /// </summary>
    public void ApplyReward(RewardAttributes reward)
    {
        if (reward.IsEmpty) return;
        
        // 应用属性奖励
        bonusStrength += reward.strengthBonus;
        bonusAgility += reward.agilityBonus;
        bonusIntelligence += reward.intelligenceBonus;
        bonusCritChance += reward.critChanceBonus;
        
        // 应用生命值奖励
        if (reward.healthBonus > 0)
        {
            bonusMaxHealth += reward.healthBonus;
            CurrentHealth += reward.healthBonus;
            UpdateHealthUI();
        }
        
        // 应用魔力奖励
        if (reward.manaBonus > 0)
        {
            bonusMaxMana += reward.manaBonus;
            CurrentMana += reward.manaBonus;
            UpdateManaUI();
        }
        
        // 应用经验奖励
        if (reward.experienceBonus > 0)
        {
            experience += reward.experienceBonus;
            CheckLevelUp();
        }
        
        // 更新UI
        UpdateAttributesUI();
        UpdateManaUI();
        
        Debug.Log($"{stats.characterName} 获得奖励:\n{reward.GetDescription()}");
    }
    
    /// <summary>
    /// 检查是否升级
    /// </summary>
    private void CheckLevelUp()
    {
        int newLevel = 1 + (experience / 100);
        if (newLevel > level)
        {
            int levelsGained = newLevel - level;
            level = newLevel;
            
            // 升级奖励属性
            bonusStrength += levelsGained * 2;
            bonusAgility += levelsGained * 1;
            bonusIntelligence += levelsGained * 1;
            bonusMaxHealth += levelsGained * 10;
            bonusMaxMana += levelsGained * 5;
            CurrentHealth += levelsGained * 10;
            CurrentMana += levelsGained * 5;
            
            UpdateHealthUI();
            UpdateManaUI();
            UpdateAttributesUI();
            
            Debug.Log($"🎉 {stats.characterName} 升级到 {level} 级！");
        }
    }
    
    // ===== 战斗属性计算方法 =====
    
    /// <summary>
    /// 获取最终攻击力（包含Buff/Debuff效果）
    /// </summary>
    public int EffectiveStrength
    {
        get
        {
            float multiplier = 1.0f + (attackBuff / 100.0f);
            return Mathf.RoundToInt(Strength * multiplier);
        }
    }
    
    /// <summary>
    /// 获取最终敏捷（包含Buff/Debuff效果）
    /// </summary>
    public int EffectiveAgility
    {
        get
        {
            float multiplier = 1.0f + (speedBuff / 100.0f);
            return Mathf.RoundToInt(Agility * multiplier);
        }
    }
    
    /// <summary>
    /// 获取最终智力（不受Buff/Debuff影响）
    /// </summary>
    public int EffectiveIntelligence
    {
        get => Intelligence;
    }
    
    /// <summary>
    /// 获取防御倍率（用于伤害计算）
    /// </summary>
    public float DefenseMultiplier
    {
        get
        {
            float multiplier = 1.0f + (defenseBuff / 100.0f);
            return Mathf.Max(0.5f, multiplier); // 最低减伤50%
        }
    }
    
    // ===== Buff/Debuff管理方法 =====
    
    /// <summary>
    /// 应用攻击Buff
    /// </summary>
    public void ApplyAttackBuff(int percent)
    {
        attackBuff += percent;
        UpdateBuffUI();
        Debug.Log($"{stats.characterName} 攻击力{(percent >= 0 ? "提升" : "降低")} {Mathf.Abs(percent)}%");
    }
    
    /// <summary>
    /// 应用防御Buff
    /// </summary>
    public void ApplyDefenseBuff(int percent)
    {
        defenseBuff += percent;
        UpdateBuffUI();
        Debug.Log($"{stats.characterName} 防御力{(percent >= 0 ? "提升" : "降低")} {Mathf.Abs(percent)}%");
    }
    
    /// <summary>
    /// 应用速度Buff
    /// </summary>
    public void ApplySpeedBuff(int percent)
    {
        speedBuff += percent;
        UpdateBuffUI();
        Debug.Log($"{stats.characterName} 速度{(percent >= 0 ? "提升" : "降低")} {Mathf.Abs(percent)}%");
    }
    
    /// <summary>
    /// 清除所有Buff/Debuff效果
    /// </summary>
    public void ClearAllBuffs()
    {
        attackBuff = 0;
        defenseBuff = 0;
        speedBuff = 0;
        UpdateBuffUI();
        Debug.Log($"{stats.characterName} 清除了所有Buff/Debuff效果");
    }
    
    /// <summary>
    /// 清除攻击Buff/Debuff
    /// </summary>
    public void ClearAttackBuffs()
    {
        attackBuff = 0;
        UpdateBuffUI();
    }
    
    /// <summary>
    /// 清除防御Buff/Debuff
    /// </summary>
    public void ClearDefenseBuffs()
    {
        defenseBuff = 0;
        UpdateBuffUI();
    }
    
    /// <summary>
    /// 清除速度Buff/Debuff
    /// </summary>
    public void ClearSpeedBuffs()
    {
        speedBuff = 0;
        UpdateBuffUI();
    }
    
    /// <summary>
    /// 获取当前Buff/Debuff效果描述
    /// </summary>
    public string GetBuffDescription()
    {
        string description = "";
        
        if (attackBuff != 0)
        {
            description += $"攻击{(attackBuff > 0 ? "提升" : "降低")}{Mathf.Abs(attackBuff)}% ";
        }
        
        if (defenseBuff != 0)
        {
            description += $"防御{(defenseBuff > 0 ? "提升" : "降低")}{Mathf.Abs(defenseBuff)}% ";
        }
        
        if (speedBuff != 0)
        {
            description += $"速度{(speedBuff > 0 ? "提升" : "降低")}{Mathf.Abs(speedBuff)}%";
        }
        
        if (isDefeated)
        {
            description += "防御姿态 ";
        }
        
        return description == "" ? "无效果" : description.Trim();
    }
    
    // ===== 技能系统方法 =====
    
    /// <summary>
    /// 获取已解锁的技能列表
    /// </summary>
    public List<SkillType> GetUnlockedSkills()
    {
        // 确保普通攻击总是已解锁
        if (!unlockedSkills.Contains(SkillType.NormalAttack))
        {
            unlockedSkills.Add(SkillType.NormalAttack);
        }
        return unlockedSkills;
    }
    
    /// <summary>
    /// 解锁新技能
    /// </summary>
    public void UnlockSkill(SkillType skill)
    {
        if (!unlockedSkills.Contains(skill))
        {
            unlockedSkills.Add(skill);
            Debug.Log($"{stats.characterName} 解锁了新技能: {SkillSystem.GetSkillName(skill)}");
        }
    }
    
    /// <summary>
    /// 获取可用的技能列表（基于已解锁和魔力充足）
    /// </summary>
    public List<SkillType> GetAvailableSkills()
    {
        List<SkillType> availableSkills = new List<SkillType>();
        
        foreach (var skill in unlockedSkills)
        {
            // 检查魔力是否足够
            if (AttributeCheck.HasEnoughMana(this, skill))
            {
                availableSkills.Add(skill);
            }
        }
        
        return availableSkills;
    }
    
    // ===== 保存系统方法 =====
    /// <summary>
    /// 从保存数据加载角色状态
    /// </summary>
    public void LoadFromSave()
    {
        var saveManager = SaveManager.Instance;
        if (saveManager == null)
        {
            Debug.Log("SaveManager未找到，使用默认初始化");
            Initialize();
            return;
        }
        
        var saveData = saveManager.GetCurrentSaveData();
        if (saveData == null || saveData.characterData == null)
        {
            Debug.Log("没有保存数据，使用默认初始化");
            Initialize();
            return;
        }
        
        // 应用保存的角色数据
        saveData.characterData.ApplyToCharacter(this);
        
        // 应用解锁的技能（从SaveData中获取）
        if (saveData.unlockedSkills != null && saveData.unlockedSkills.Count > 0)
        {
            // 清空现有技能
            unlockedSkills.Clear();
            
            // 应用保存的技能（确保普通攻击总是已解锁）
            foreach (var skill in GetUnlockedSkills())
            {
                if (!unlockedSkills.Contains(skill))
                {
                    unlockedSkills.Add(skill);
                }
            }
            
            Debug.Log($"从存档加载了 {unlockedSkills.Count} 个技能");
            foreach (var skill in unlockedSkills)
            {
                Debug.Log($"  - {SkillSystem.GetSkillName(skill)}");
            }
        }
        else
        {
            // 如果没有保存的技能数据，使用默认初始化
            InitializeSkills();
        }
        
        Debug.Log($"{stats.characterName} 从保存加载完成");
    }
    
    /// <summary>
    /// 获取用于保存的角色数据
    /// </summary>
    public CharacterSaveData GetSaveData()
    {
        return CharacterSaveData.FromCharacter(this);
    }
    
    /// <summary>
    /// 应用来自保存的角色数据
    /// </summary>
    public void ApplySaveData(CharacterSaveData saveData)
    {
        if (saveData != null)
        {
            saveData.ApplyToCharacter(this);
        }
    }
}