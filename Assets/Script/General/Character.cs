using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
    
    [Header("魔力系统")]
    [SerializeField] private int maxMana;
    [SerializeField] private int currentMana;
    
    [Header("奖励加成")]
    [SerializeField]private int bonusStrength = 0;
    [SerializeField]private int bonusAgility = 0;
    [SerializeField]private int bonusIntelligence = 0;
    [SerializeField]private int bonusMaxHealth = 0;
    [SerializeField]private int bonusMaxMana = 0;  // 新增：最大魔力奖励
    [SerializeField]private int bonusCritChance = 0;
    [SerializeField]private int experience = 0;
    [SerializeField]private int level = 1;
    
    [Header("UI组件")]
    public Image PortraitImage;
    public Slider HealthBar;
    public Slider ManaBar;  // 新增：魔力条
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI HpText;
    public TextMeshProUGUI ManaText;  // 新增：魔力文本
    public TextMeshProUGUI StrengthText;
    public TextMeshProUGUI AgilityText;
    public TextMeshProUGUI IntelligenceText;
    public TextMeshProUGUI LevelText;

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        Initialize();
    }

    /// <summary>
    /// 初始化角色
    /// </summary>
    public void Initialize()
    {
        CurrentHealth = MaxHealth;
        currentMana = MaxMana;  // 初始化魔力
        if (NameText) NameText.text = stats.characterName;
        if (PortraitImage) PortraitImage.sprite = stats.portrait;
        isDefeated = false;
        
        UpdateHealthUI();
        UpdateManaUI();  // 新增：更新魔力UI
        UpdateAttributesUI();
        
        Debug.Log($"{stats.characterName} 初始化: 等级{level} 经验{experience} 智力{Intelligence} 魔力{currentMana}/{MaxMana}");
    }

    // ===== 属性获取器 =====
    
    public int BaseStrength => stats.strength;
    public int BaseAgility => stats.agility;
    public int BaseIntelligence => stats.intelligence;
    public int BaseMaxHealth => stats.maxHealth;
    public int BaseMaxMana => stats.intelligence * 2;  // 最大魔力基于智力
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
        get => (stats.intelligence * 2) + bonusMaxMana + (level * 2);  // 智力×2 + 奖励 + 等级加成
        private set => maxMana = value;
    }
    
    public int CurrentMana
    {
        get => currentMana;
        private set => currentMana = Mathf.Clamp(value, 0, MaxMana);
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
        int restoreAmount = Mathf.Max(1, Intelligence / 5);  // 每回合恢复智力/5的魔力
        RestoreMana(restoreAmount);
        
        Debug.Log($"{stats.characterName} 本回合恢复 {restoreAmount} 点魔力（基于智力 {Intelligence}）");
    }
    
    /// <summary>
    /// 获取魔力消耗倍率（用于计算技能实际消耗）
    /// </summary>
    public float GetManaCostMultiplier()
    {
        // 智力越高，技能消耗相对越少
        float multiplier = 1.0f - (Intelligence * 0.005f);  // 每点智力减少0.5%魔力消耗
        return Mathf.Clamp(multiplier, 0.5f, 1.0f);  // 最低50%消耗
    }

    // ===== 角色行为 =====
    
    public void TakeDamage(int dmg)
    {
        if (dmg <= 0) return;
        
        CurrentHealth = Mathf.Max(CurrentHealth - dmg, 0);
        UpdateHealthUI();
        
        if (CurrentHealth <= 0) Die();
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;
        
        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);
        UpdateHealthUI();
    }
    
    public void SetDefending(bool defending)
    {
        isDefeated = defending;
    }

    private void UpdateHealthUI()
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
    private void UpdateManaUI()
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
    private void UpdateAttributesUI()
    {
        if (StrengthText) StrengthText.text = $"力量: {Strength}";
        if (AgilityText) AgilityText.text = $"敏捷: {Agility}";
        if (IntelligenceText) IntelligenceText.text = $"智力: {Intelligence}";
        if (LevelText) LevelText.text = $"等级: {Level}";
    }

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
            bonusMaxMana += levelsGained * 5;  // 升级增加魔力上限
            CurrentHealth += levelsGained * 10;
            CurrentMana += levelsGained * 5;
            
            UpdateHealthUI();
            UpdateManaUI();
            UpdateAttributesUI();
            
            Debug.Log($"🎉 {stats.characterName} 升级到 {level} 级！");
        }
    }
    
    /// <summary>
    /// 获取角色详细信息
    /// </summary>
    public string GetCharacterInfo()
    {
        return $"{stats.characterName} (等级{level})\n" +
               $"生命: {CurrentHealth}/{MaxHealth}\n" +
               $"魔力: {CurrentMana}/{MaxMana}\n" +
               $"力量: {Strength} 敏捷: {Agility} 智力: {Intelligence}\n" +
               $"暴击: {CritChance}% 经验: {experience}";
    }
    
    /// <summary>
    /// 重置所有奖励（用于测试）
    /// </summary>
    public void ResetBonuses()
    {
        bonusStrength = 0;
        bonusAgility = 0;
        bonusIntelligence = 0;
        bonusMaxHealth = 0;
        bonusMaxMana = 0;
        bonusCritChance = 0;
        experience = 0;
        level = 1;
        currentMana = MaxMana;
        Initialize();
    }
}