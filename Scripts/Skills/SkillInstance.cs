using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Skills
{
    [System.Serializable]
    public class SkillInstance
    {
        [SerializeField] private SkillDataSO _skillData;
        [SerializeField] private int _currentLevel;
        [SerializeField] private int _experience;
        [SerializeField] private int _currentCooldown;
        [SerializeField] private bool _isOnCooldown;

        public event Action<SkillInstance> OnSkillUsed;
        public event Action<SkillInstance> OnSkillCooldownEnd;
        public event Action<SkillInstance> OnSkillLevelUp;

        public SkillDataSO SkillData => _skillData;
        public int CurrentLevel => _currentLevel;
        public int Experience => _experience;
        public int CurrentCooldown => _currentCooldown;
        public bool IsOnCooldown => _isOnCooldown;

        public int ActualMPCost
        {
            get
            {
                if (_skillData == null)
                    return 0;
                
                int cost = _skillData.MPCost;
                for (int i = 1; i < _currentLevel; i++)
                {
                    cost += _skillData.UpgradePerLevel.MPCostPerLevel;
                }
                return cost;
            }
        }

        public int ActualRange
        {
            get
            {
                if (_skillData == null)
                    return 0;
                
                int range = _skillData.Range;
                for (int i = 1; i < _currentLevel; i++)
                {
                    range += _skillData.UpgradePerLevel.RangePerLevel;
                }
                return range;
            }
        }

        public int ActualAreaOfEffect
        {
            get
            {
                if (_skillData == null)
                    return 0;
                
                int area = _skillData.AreaOfEffect;
                for (int i = 1; i < _currentLevel; i++)
                {
                    area += _skillData.UpgradePerLevel.AreaPerLevel;
                }
                return area;
            }
        }

        public int ActualDamage
        {
            get
            {
                if (_skillData == null)
                    return 0;
                
                int damage = _skillData.BaseDamage;
                for (int i = 1; i < _currentLevel; i++)
                {
                    damage += _skillData.UpgradePerLevel.DamagePerLevel;
                }
                return damage;
            }
        }

        public int ActualHealing
        {
            get
            {
                if (_skillData == null)
                    return 0;
                
                int healing = _skillData.BaseHealing;
                for (int i = 1; i < _currentLevel; i++)
                {
                    healing += _skillData.UpgradePerLevel.HealingPerLevel;
                }
                return healing;
            }
        }

        public SkillInstance(SkillDataSO data, int initialLevel = 1)
        {
            _skillData = data;
            _currentLevel = Mathf.Clamp(initialLevel, 1, data.MaxSkillLevel);
            _experience = 0;
            _currentCooldown = 0;
            _isOnCooldown = false;
        }

        public bool CanUse(Character.Character caster)
        {
            if (_skillData == null)
                return false;
            
            if (caster == null)
                return false;
            
            if (_isOnCooldown && _currentCooldown > 0)
                return false;
            
            if (caster.CurrentMP < ActualMPCost)
                return false;
            
            return true;
        }

        public bool Use(Character.Character caster, List<GridCell> targets)
        {
            if (!CanUse(caster))
                return false;
            
            // 消耗MP
            caster.ApplyMPCost(ActualMPCost);
            
            // 应用技能效果
            ApplySkillEffect(caster, targets);
            
            // 设置冷却
            if (_skillData.Cooldown > 0)
            {
                _currentCooldown = _skillData.Cooldown;
                _isOnCooldown = true;
            }
            
            // 添加经验（使用技能获得经验）
            AddExperience(10);
            
            OnSkillUsed?.Invoke(this);
            
            return true;
        }

        private void ApplySkillEffect(Character.Character caster, List<GridCell> targets)
        {
            if (_skillData == null || targets == null)
                return;
            
            switch (_skillData.SkillType)
            {
                case SkillType.Attack:
                    ApplyAttackEffect(caster, targets);
                    break;
                
                case SkillType.Healing:
                    ApplyHealingEffect(caster, targets);
                    break;
                
                case SkillType.Buff:
                    ApplyBuffEffect(caster, targets);
                    break;
                
                case SkillType.Debuff:
                    ApplyDebuffEffect(caster, targets);
                    break;
                
                case SkillType.Utility:
                    ApplyUtilityEffect(caster, targets);
                    break;
            }
        }

        private void ApplyAttackEffect(Character.Character caster, List<GridCell> targets)
        {
            int baseDamage = ActualDamage;
            
            // 计算伤害（基于施法者的攻击力或魔法攻击力）
            int casterPower = _skillData.IsMagicDamage ? caster.MagicAttack : caster.Attack;
            int totalDamage = baseDamage + Mathf.FloorToInt(casterPower * 0.5f);
            
            foreach (var targetCell in targets)
            {
                if (targetCell.IsOccupied && targetCell.Unit != null)
                {
                    Character.Character target = targetCell.Unit;
                    
                    // 检查是否是敌方
                    if (target.Team != caster.Team)
                    {
                        target.ApplyDamage(totalDamage, _skillData.IsMagicDamage);
                        
                        // 应用状态效果
                        ApplyConditions(target);
                        
                        Debug.Log($"{caster.gameObject.name} attacked {target.gameObject.name} for {totalDamage} damage!");
                    }
                }
            }
        }

        private void ApplyHealingEffect(Character.Character caster, List<GridCell> targets)
        {
            int baseHealing = ActualHealing;
            
            // 治疗者的治疗加成
            int healingBonus = 0;
            if (caster is Healer healer)
            {
                healingBonus = Mathf.FloorToInt(baseHealing * 0.3f);
            }
            
            int totalHealing = baseHealing + healingBonus;
            
            foreach (var targetCell in targets)
            {
                if (targetCell.IsOccupied && targetCell.Unit != null)
                {
                    Character.Character target = targetCell.Unit;
                    
                    // 检查是否是友方
                    if (target.Team == caster.Team)
                    {
                        target.ApplyHealing(totalHealing);
                        
                        // 应用状态效果
                        ApplyConditions(target);
                        
                        Debug.Log($"{caster.gameObject.name} healed {target.gameObject.name} for {totalHealing} HP!");
                    }
                }
            }
        }

        private void ApplyBuffEffect(Character.Character caster, List<GridCell> targets)
        {
            foreach (var targetCell in targets)
            {
                if (targetCell.IsOccupied && targetCell.Unit != null)
                {
                    Character.Character target = targetCell.Unit;
                    
                    if (target.Team == caster.Team)
                    {
                        ApplyConditions(target);
                        Debug.Log($"{caster.gameObject.name} applied buff to {target.gameObject.name}!");
                    }
                }
            }
        }

        private void ApplyDebuffEffect(Character.Character caster, List<GridCell> targets)
        {
            foreach (var targetCell in targets)
            {
                if (targetCell.IsOccupied && targetCell.Unit != null)
                {
                    Character.Character target = targetCell.Unit;
                    
                    if (target.Team != caster.Team)
                    {
                        ApplyConditions(target);
                        Debug.Log($"{caster.gameObject.name} applied debuff to {target.gameObject.name}!");
                    }
                }
            }
        }

        private void ApplyUtilityEffect(Character.Character caster, List<GridCell> targets)
        {
            // 工具类技能：如传送、探索等
            Debug.Log($"{caster.gameObject.name} used utility skill!");
        }

        private void ApplyConditions(Character.Character target)
        {
            if (_skillData.AppliedConditions == null)
                return;
            
            foreach (var condition in _skillData.AppliedConditions)
            {
                if (UnityEngine.Random.Range(0, 100) < condition.Chance)
                {
                    target.AddCondition(condition.ConditionType, condition.Duration);
                }
            }
        }

        public void ReduceCooldown()
        {
            if (_isOnCooldown && _currentCooldown > 0)
            {
                _currentCooldown--;
                
                if (_currentCooldown <= 0)
                {
                    _isOnCooldown = false;
                    OnSkillCooldownEnd?.Invoke(this);
                }
            }
        }

        public void AddExperience(int amount)
        {
            if (_currentLevel >= _skillData.MaxSkillLevel)
                return;
            
            _experience += amount;
            
            int expNeeded = _skillData.ExperienceToNextLevel * _currentLevel;
            
            while (_experience >= expNeeded && _currentLevel < _skillData.MaxSkillLevel)
            {
                _experience -= expNeeded;
                _currentLevel++;
                expNeeded = _skillData.ExperienceToNextLevel * _currentLevel;
                
                OnSkillLevelUp?.Invoke(this);
                Debug.Log($"Skill {_skillData.DisplayName} leveled up to {_currentLevel}!");
            }
        }

        public void ResetCooldown()
        {
            _currentCooldown = 0;
            _isOnCooldown = false;
        }

        public void SetCooldown(int cooldown)
        {
            _currentCooldown = cooldown;
            _isOnCooldown = cooldown > 0;
        }

        public bool Use(Character.Character caster, Character.Character target)
        {
            if (!CanUse(caster))
                return false;
            
            if (_skillData == null)
                return false;

            caster.ApplyMPCost(ActualMPCost);

            List<GridCell> targetCells = new List<GridCell>();
            GridCell targetCell = GridManager.Instance.GetCell(target.GridPosition);
            if (targetCell != null)
            {
                targetCells.Add(targetCell);
            }

            ApplySkillEffect(caster, targetCells);

            if (_skillData.Cooldown > 0)
            {
                _currentCooldown = _skillData.Cooldown;
                _isOnCooldown = true;
            }

            AddExperience(10);

            OnSkillUsed?.Invoke(this);

            return true;
        }
    }
}
