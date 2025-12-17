using UnityEngine;

/// <summary>
/// 简单奖励配置，可附加到敌人角色上
/// </summary>
public class SimpleRewardConfig : MonoBehaviour
{
    [Header("基础奖励")]
    public RewardAttributes baseReward = new RewardAttributes();
    
    [Header("随机奖励范围")]
    public bool useRandomRewards = false;
    public int minStrengthBonus = 0;
    public int maxStrengthBonus = 2;
    public int minAgilityBonus = 0;
    public int maxAgilityBonus = 2;
    public int minHealthBonus = 0;
    public int maxHealthBonus = 10;
    public int minExperienceBonus = 5;
    public int maxExperienceBonus = 20;
    
    /// <summary>
    /// 获取奖励
    /// </summary>
    public RewardAttributes GetReward()
    {
        if (useRandomRewards)
        {
            return new RewardAttributes
            {
                strengthBonus = Random.Range(minStrengthBonus, maxStrengthBonus + 1),
                agilityBonus = Random.Range(minAgilityBonus, maxAgilityBonus + 1),
                healthBonus = Random.Range(minHealthBonus, maxHealthBonus + 1),
                experienceBonus = Random.Range(minExperienceBonus, maxExperienceBonus + 1)
            };
        }
        else
        {
            return baseReward;
        }
    }
}