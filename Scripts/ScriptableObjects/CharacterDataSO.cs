using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using System.Collections.Generic;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewCharacter", menuName = "TurnBasedTactics/Character Data")]
    public class CharacterDataSO : BaseSO
    {
        [Header("职业信息")]
        [SerializeField] private CharacterClass _characterClass;
        [SerializeField] private Team _team;
        
        [Header("等级与经验")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _experience = 0;
        [SerializeField] private int _experienceToNextLevel = 100;
        
        [Header("基础属性")]
        [SerializeField] private CharacterStats _baseStats;
        
        [Header("成长率")]
        [SerializeField] private CharacterStats _growthRates;
        
        [Header("技能")]
        [SerializeField] private List<SkillDataSO> _availableSkills;
        [SerializeField] private SkillDataSO _basicAttackSkill;
        
        [Header("视觉与音频")]
        [SerializeField] private Sprite _portrait;
        [SerializeField] private GameObject _characterPrefab;
        [SerializeField] private Color _teamColor;

        public CharacterClass CharacterClass => _characterClass;
        public Team Team => _team;
        public int Level => _level;
        public int Experience => _experience;
        public int ExperienceToNextLevel => _experienceToNextLevel;
        public CharacterStats BaseStats => _baseStats;
        public CharacterStats GrowthRates => _growthRates;
        public List<SkillDataSO> AvailableSkills => _availableSkills;
        public SkillDataSO BasicAttackSkill => _basicAttackSkill;
        public Sprite Portrait => _portrait;
        public GameObject CharacterPrefab => _characterPrefab;
        public Color TeamColor => _teamColor;

        public CharacterStats GetStatsAtLevel(int level)
        {
            CharacterStats stats = _baseStats;
            for (int i = 1; i < level; i++)
            {
                stats += _growthRates;
            }
            return stats;
        }
    }
}
