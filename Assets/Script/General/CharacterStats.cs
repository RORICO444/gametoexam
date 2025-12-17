using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Character Stats")]
public class CharacterStats : ScriptableObject
{
    public string characterName;
    public Sprite portrait;
    public int maxHealth = 100;
    public int strength = 10;
    public int agility = 10;
    public int intelligence = 10;
    [Range(0, 100)]
    public int critChance = 10;
}