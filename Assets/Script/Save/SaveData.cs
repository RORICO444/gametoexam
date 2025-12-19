using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    // 基础信息
    public string saveName;
    public DateTime saveTime;
    public string version = "1.0";
    
    // 场景信息
    public string currentSceneName;
    public Vector3 playerPosition;
    public Quaternion playerRotation;
    public GameState gameState;
    
    // 角色数据
    public CharacterSaveData characterData;
    
    // 游戏进度
    public int totalPlayTime;
    public List<string> completedQuests = new List<string>();
    public List<string> unlockedAreas = new List<string>();
    
    // 物品栏
    public Dictionary<string, int> inventoryItems = new Dictionary<string, int>();
    
    // 解锁的技能
    public List<SkillType> unlockedSkills = new List<SkillType>();
    
    // 检查是否有有效数据
    public bool HasValidData()
    {
        return !string.IsNullOrEmpty(currentSceneName) && characterData != null;
    }
}

[System.Serializable]
public class CharacterSaveData
{
    // 基础属性
    public int currentHealth;
    public int currentMana;
    public int experience;
    public int level;
    
    // 基础属性值
    public int baseStrength;
    public int baseAgility;
    public int baseIntelligence;
    
    // 奖励加成
    public int bonusStrength;
    public int bonusAgility;
    public int bonusIntelligence;
    public int bonusMaxHealth;
    public int bonusMaxMana;
    public int bonusCritChance;
    
    // 角色名称
    public string characterName;
    
    // 从Character组件创建保存数据
    public static CharacterSaveData FromCharacter(Character character)
    {
        if (character == null) return null;
        
        return new CharacterSaveData
        {
            characterName = character.name,
            
            currentHealth = character.CurrentHealth,
            currentMana = character.CurrentMana,
            experience = character.Experience,
            level = character.Level,
            
            baseStrength = character.BaseStrength,
            baseAgility = character.BaseAgility,
            baseIntelligence = character.BaseIntelligence,
            
            bonusStrength = character.bonusStrength,
            bonusAgility = character.bonusAgility,
            bonusIntelligence = character.bonusIntelligence,
            bonusMaxHealth = character.bonusMaxHealth,
            bonusMaxMana = character.bonusMaxMana,
            bonusCritChance = character.bonusCritChance,
        };
    }
    
    // 将保存数据应用到Character组件
    public void ApplyToCharacter(Character character)
    {
        if (character == null) 
        {
            Debug.LogWarning("角色对象为空，无法应用保存数据");
            return;
        }

        if (character.name == "Player")
        {
            Debug.Log($"正在应用保存数据到角色: {character.name}");
            Debug.Log($"生命值: {currentHealth}/{character.MaxHealth}, 魔力: {currentMana}/{character.MaxMana}");
            Debug.Log($"经验: {experience}, 等级: {level}");

            // 设置基本属性
            character.CurrentHealth = currentHealth;
            character.CurrentMana = currentMana;
            character.experience = experience;
            character.level = level;

            // 应用奖励加成
            character.bonusStrength = bonusStrength;
            character.bonusAgility = bonusAgility;
            character.bonusIntelligence = bonusIntelligence;
            character.bonusMaxHealth = bonusMaxHealth;
            character.bonusMaxMana = bonusMaxMana;
            character.bonusCritChance = bonusCritChance;

            Debug.Log($"属性加成: 力量+{bonusStrength}, 敏捷+{bonusAgility}, 智力+{bonusIntelligence}");

            // 更新UI
            character.UpdateHealthUI();
            character.UpdateManaUI();
            character.UpdateAttributesUI();

            Debug.Log($"角色 {character.name} 从保存加载完成");
        }
    }
}