using UnityEngine;
using TurnBasedTactics.Character;
using TurnBasedTactics.Skills;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Progression
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance;

        [Header("经验配置")]
        [SerializeField] private int _baseExperiencePerLevel = 100;
        [SerializeField] private float _experienceMultiplier = 1.5f;
        [SerializeField] private int _maxLevel = 99;

        [Header("技能经验")]
        [SerializeField] private int _baseSkillExperience = 50;
        [SerializeField] private float _skillExperienceMultiplier = 1.2f;

        public event Action<Character.Character> OnCharacterLevelUp;
        public event Action<SkillInstance> OnSkillLevelUp;

        public int BaseExperiencePerLevel => _baseExperiencePerLevel;
        public float ExperienceMultiplier => _experienceMultiplier;
        public int MaxLevel => _maxLevel;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public int CalculateExperienceToNextLevel(int currentLevel)
        {
            if (currentLevel >= _maxLevel)
            {
                return 0;
            }

            return Mathf.FloorToInt(_baseExperiencePerLevel * Mathf.Pow(_experienceMultiplier, currentLevel - 1));
        }

        public int CalculateKillExperience(Character.Character killer, Character.Character victim)
        {
            if (killer == null || victim == null)
            {
                return 0;
            }

            int baseExp = 50;
            int levelDifference = victim.CurrentLevel - killer.CurrentLevel;

            // 根据等级差异调整经验
            float levelMultiplier = 1f;
            if (levelDifference > 0)
            {
                levelMultiplier = 1f + (levelDifference * 0.2f);
            }
            else if (levelDifference < -5)
            {
                levelMultiplier = 0.1f; // 等级差太大，经验很少
            }

            // 根据职业调整
            float classMultiplier = 1f;
            if (victim.CharacterData != null)
            {
                switch (victim.CharacterData.CharacterClass)
                {
                    case CharacterClass.Mage:
                        classMultiplier = 1.2f;
                        break;
                    case CharacterClass.Healer:
                        classMultiplier = 1.1f;
                        break;
                    case CharacterClass.Warrior:
                        classMultiplier = 1.3f;
                        break;
                    case CharacterClass.Archer:
                        classMultiplier = 1.15f;
                        break;
                }
            }

            return Mathf.FloorToInt(baseExp * levelMultiplier * classMultiplier);
        }

        public void DistributeBattleExperience(List<Character.Character> participants, int baseExperience)
        {
            if (participants == null || participants.Count == 0)
            {
                return;
            }

            int aliveCount = 0;
            foreach (var unit in participants)
            {
                if (unit.IsAlive)
                {
                    aliveCount++;
                }
            }

            if (aliveCount == 0)
            {
                return;
            }

            int expPerUnit = baseExperience / aliveCount;

            foreach (var unit in participants)
            {
                if (unit.IsAlive)
                {
                    AddCharacterExperience(unit, expPerUnit);
                }
            }
        }

        public void AddCharacterExperience(Character.Character character, int amount)
        {
            if (character == null)
            {
                return;
            }

            if (character.CurrentLevel >= _maxLevel)
            {
                return;
            }

            int currentExp = character.CurrentExperience;
            int expToNext = CalculateExperienceToNextLevel(character.CurrentLevel);
            int newExp = currentExp + amount;

            while (newExp >= expToNext && character.CurrentLevel < _maxLevel)
            {
                newExp -= expToNext;
                character.AddExperience(expToNext); // 这会触发升级
                
                OnCharacterLevelUp?.Invoke(character);
                
                expToNext = CalculateExperienceToNextLevel(character.CurrentLevel);
            }

            if (newExp > 0)
            {
                character.AddExperience(newExp);
            }

            Debug.Log($"{character.gameObject.name} gained {amount} experience!");
        }

        public int CalculateSkillExperienceToNextLevel(int skillLevel, int maxLevel)
        {
            if (skillLevel >= maxLevel)
            {
                return 0;
            }

            return Mathf.FloorToInt(_baseSkillExperience * Mathf.Pow(_skillExperienceMultiplier, skillLevel - 1));
        }

        public void AddSkillExperience(SkillInstance skill, int amount)
        {
            if (skill == null)
            {
                return;
            }

            if (skill.CurrentLevel >= skill.SkillData.MaxSkillLevel)
            {
                return;
            }

            skill.AddExperience(amount);

            OnSkillLevelUp?.Invoke(skill);
        }

        public void AwardSkillUsageExperience(Character.Character character, SkillInstance skill)
        {
            if (character == null || skill == null)
            {
                return;
            }

            // 基础使用经验
            int baseExp = 10;

            // 根据技能类型调整
            float skillMultiplier = 1f;
            switch (skill.SkillData.SkillType)
            {
                case SkillType.Attack:
                    skillMultiplier = 1.2f;
                    break;
                case SkillType.Healing:
                    skillMultiplier = 1.1f;
                    break;
                case SkillType.Buff:
                case SkillType.Debuff:
                    skillMultiplier = 1.05f;
                    break;
            }

            int totalExp = Mathf.FloorToInt(baseExp * skillMultiplier);
            AddSkillExperience(skill, totalExp);
        }

        public CharacterStats GetStatsAtLevel(Character.Character character, int level)
        {
            if (character == null || character.CharacterData == null)
            {
                return default;
            }

            return character.CharacterData.GetStatsAtLevel(level);
        }

        public void ResetCharacterProgression(Character.Character character)
        {
            if (character == null)
            {
                return;
            }

            // 重置到1级
            while (character.CurrentLevel > 1)
            {
                // TODO: 实现降级
            }
        }
    }
}
