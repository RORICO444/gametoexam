using System.Collections.Generic;
using UnityEngine;

public class ProfessionSelector : MonoBehaviour, Interactable
{
    [SerializeField] private ProfessionType professionType;
    [SerializeField] private string professionName = "职业";
    
    [Header("属性加成")]
    [SerializeField] private int strengthBonus = 0;
    [SerializeField] private int agilityBonus = 0;
    [SerializeField] private int intelligenceBonus = 0;
    [SerializeField] private int healthBonus = 0;
    [SerializeField] private int manaBonus = 0;
    [SerializeField] private int critBonus = 0;
    
    [Header("初始技能")]
    [SerializeField] private SkillType[] startingSkills;
    
    private bool isUsed = false;
    
    public void Interact()
    {
        if (isUsed) return;
        
        RewardAttributes reward = new RewardAttributes
        {
            strengthBonus = strengthBonus,
            agilityBonus = agilityBonus,
            intelligenceBonus = intelligenceBonus,
            healthBonus = healthBonus,
            manaBonus = manaBonus,
            critChanceBonus = critBonus,
            skillUnlocks = new List<SkillType>(startingSkills)
        };
        
        ApplyToAllPlayers(reward);
        
        isUsed = true;
        gameObject.SetActive(false);
        
        Debug.Log($"已选择职业: {professionName}");
        foreach ( SkillType skill in startingSkills )
        {
            BattleManager.Instance.UnlockPlayerSkill(skill);
            
        }
    }
    
    private void ApplyToAllPlayers(RewardAttributes reward)
    {
        Character[] allCharacters = FindObjectsOfType<Character>();
        
        foreach (Character character in allCharacters)
        {
            if (character.gameObject.CompareTag("Player"))
            {
                character.ApplyReward(reward);
            }
        }
    }
    
}