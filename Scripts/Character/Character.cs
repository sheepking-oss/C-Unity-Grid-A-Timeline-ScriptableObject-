using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Equipment;
using TurnBasedTactics.Skills;
using TurnBasedTactics.SaveSystem;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Character
{
    public class Character : MonoBehaviour
    {
        [Header("角色数据")]
        [SerializeField] protected CharacterDataSO _characterData;
        [SerializeField] protected Team _team;
        
        [Header("位置")]
        [SerializeField] protected GridPosition _gridPosition;
        
        [Header("状态")]
        [SerializeField] protected bool _isAlive = true;
        [SerializeField] protected bool _hasMoved = false;
        [SerializeField] protected bool _hasActed = false;
        
        [Header("属性")]
        [SerializeField] protected CharacterStats _currentStats;
        [SerializeField] protected CharacterStats _bonusStats;
        
        [Header("状态效果")]
        [SerializeField] protected List<ActiveCondition> _activeConditions;
        
        [Header("技能")]
        [SerializeField] protected List<SkillInstance> _skills;
        [SerializeField] protected SkillInstance _basicAttack;
        
        [Header("装备")]
        [SerializeField] protected EquipmentSlot _equipmentSlots;
        
        [Header("经验与等级")]
        [SerializeField] protected int _currentLevel = 1;
        [SerializeField] protected int _currentExperience = 0;
        [SerializeField] protected int _experienceToNextLevel = 100;

        public event Action<int> OnHPChanged;
        public event Action<int> OnMPChanged;
        public event Action OnDeath;
        public event Action OnLevelUp;
        public event Action<ConditionType> OnConditionAdded;
        public event Action<ConditionType> OnConditionRemoved;

        public CharacterDataSO CharacterData => _characterData;
        public Team Team => _team;
        public GridPosition GridPosition => _gridPosition;
        public bool IsAlive => _isAlive;
        public bool HasMoved => _hasMoved;
        public bool HasActed => _hasActed;
        public CharacterStats CurrentStats => _currentStats;
        public CharacterStats BonusStats => _bonusStats;
        public List<ActiveCondition> ActiveConditions => _activeConditions;
        public List<SkillInstance> Skills => _skills;
        public SkillInstance BasicAttack => _basicAttack;
        public int CurrentLevel => _currentLevel;
        public int CurrentExperience => _currentExperience;
        public int ExperienceToNextLevel => _experienceToNextLevel;

        public int MaxHP => _currentStats.MaxHP + _bonusStats.MaxHP;
        public int CurrentHP
        {
            get => _currentStats.CurrentHP;
            set
            {
                _currentStats.CurrentHP = Mathf.Clamp(value, 0, MaxHP);
                OnHPChanged?.Invoke(_currentStats.CurrentHP);
                
                if (_currentStats.CurrentHP <= 0 && _isAlive)
                {
                    Die();
                }
            }
        }

        public int MaxMP => _currentStats.MaxMP + _bonusStats.MaxMP;
        public int CurrentMP
        {
            get => _currentStats.CurrentMP;
            set
            {
                _currentStats.CurrentMP = Mathf.Clamp(value, 0, MaxMP);
                OnMPChanged?.Invoke(_currentStats.CurrentMP);
            }
        }

        public int Attack => _currentStats.Attack + _bonusStats.Attack;
        public int Defense => _currentStats.Defense + _bonusStats.Defense;
        public int MagicAttack => _currentStats.MagicAttack + _bonusStats.MagicAttack;
        public int MagicDefense => _currentStats.MagicDefense + _bonusStats.MagicDefense;
        public int Speed => _currentStats.Speed + _bonusStats.Speed;
        public int MoveRange => _currentStats.MoveRange + _bonusStats.MoveRange;
        public int AttackRange => _currentStats.AttackRange + _bonusStats.AttackRange;

        protected virtual void Awake()
        {
            _activeConditions = new List<ActiveCondition>();
            _skills = new List<SkillInstance>();
            _bonusStats = new CharacterStats();
        }

        public virtual void Initialize(CharacterDataSO data, Team team, GridPosition position)
        {
            _characterData = data;
            _team = team;
            _gridPosition = position;
            
            if (data != null)
            {
                _currentLevel = data.Level;
                _currentExperience = data.Experience;
                _experienceToNextLevel = data.ExperienceToNextLevel;
                _currentStats = data.GetStatsAtLevel(_currentLevel);
                _currentStats.CurrentHP = _currentStats.MaxHP;
                _currentStats.CurrentMP = _currentStats.MaxMP;
                
                // 初始化技能
                if (data.BasicAttackSkill != null)
                {
                    _basicAttack = new SkillInstance(data.BasicAttackSkill, 1);
                }
                
                if (data.AvailableSkills != null)
                {
                    foreach (var skillData in data.AvailableSkills)
                    {
                        if (skillData != null)
                        {
                            _skills.Add(new SkillInstance(skillData, 1));
                        }
                    }
                }
            }
            
            _isAlive = true;
            _hasMoved = false;
            _hasActed = false;
        }

        public virtual void InitializeForBattle()
        {
            _hasMoved = false;
            _hasActed = false;
            _currentStats.CurrentHP = MaxHP;
            _currentStats.CurrentMP = MaxMP;
            _activeConditions.Clear();
            RecalculateBonusStats();
        }

        public virtual void ResetActionPoints()
        {
            _hasActed = false;
        }

        public virtual void ResetMovementPoints()
        {
            _hasMoved = false;
        }

        public virtual bool CanAct()
        {
            return _isAlive && !_hasActed;
        }

        public virtual bool CanMove()
        {
            return _isAlive && !_hasMoved;
        }

        public virtual void SetPosition(GridPosition newPosition)
        {
            _gridPosition = newPosition;
            transform.position = GridManager.Instance.GetWorldPosition(newPosition);
        }

        public virtual void SetHasMoved(bool value)
        {
            _hasMoved = value;
        }

        public virtual void SetHasActed(bool value)
        {
            _hasActed = value;
        }

        public virtual void ApplyDamage(int damage, bool isMagic = false)
        {
            int defense = isMagic ? MagicDefense : Defense;
            int terrainDefenseBonus = 0;
            
            GridCell currentCell = GridManager.Instance.GetCell(_gridPosition);
            if (currentCell != null)
            {
                terrainDefenseBonus = currentCell.GetDefenseBonus();
            }
            
            int totalDefense = defense + terrainDefenseBonus;
            int actualDamage = Mathf.Max(1, damage - totalDefense);
            
            CurrentHP -= actualDamage;
            
            Debug.Log($"{gameObject.name} took {actualDamage} damage!");
        }

        public virtual void ApplyHealing(int amount)
        {
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            Debug.Log($"{gameObject.name} healed for {amount} HP!");
        }

        public virtual void ApplyMPCost(int amount)
        {
            CurrentMP -= amount;
        }

        public virtual void ApplyMPRestore(int amount)
        {
            CurrentMP = Mathf.Min(MaxMP, CurrentMP + amount);
        }

        public virtual void AddCondition(ConditionType condition, int duration)
        {
            ActiveCondition existingCondition = _activeConditions.Find(c => c.ConditionType == condition);
            
            if (existingCondition != null)
            {
                existingCondition.Duration = Mathf.Max(existingCondition.Duration, duration);
            }
            else
            {
                _activeConditions.Add(new ActiveCondition(condition, duration));
                OnConditionAdded?.Invoke(condition);
            }
            
            Debug.Log($"{gameObject.name} gained condition: {condition} for {duration} turns!");
        }

        public virtual void RemoveCondition(ConditionType condition)
        {
            int index = _activeConditions.FindIndex(c => c.ConditionType == condition);
            if (index >= 0)
            {
                _activeConditions.RemoveAt(index);
                OnConditionRemoved?.Invoke(condition);
                Debug.Log($"{gameObject.name} lost condition: {condition}");
            }
        }

        public virtual bool HasCondition(ConditionType condition)
        {
            return _activeConditions.Exists(c => c.ConditionType == condition);
        }

        public virtual void ApplyStartTurnEffects()
        {
            // 应用状态效果
            for (int i = _activeConditions.Count - 1; i >= 0; i--)
            {
                var condition = _activeConditions[i];
                
                switch (condition.ConditionType)
                {
                    case ConditionType.Poisoned:
                        ApplyDamage(5);
                        break;
                    case ConditionType.Burned:
                        ApplyDamage(3);
                        break;
                }
                
                condition.Duration--;
                
                if (condition.Duration <= 0)
                {
                    RemoveCondition(condition.ConditionType);
                }
            }
        }

        public virtual void ApplyEndTurnEffects()
        {
            // 回合结束效果
        }

        public virtual void AddExperience(int amount)
        {
            _currentExperience += amount;
            
            while (_currentExperience >= _experienceToNextLevel && _currentLevel < 99)
            {
                LevelUp();
            }
        }

        protected virtual void LevelUp()
        {
            _currentExperience -= _experienceToNextLevel;
            _currentLevel++;
            _experienceToNextLevel = CalculateExperienceToNextLevel(_currentLevel);
            
            // 应用成长率
            if (_characterData != null)
            {
                _currentStats = _characterData.GetStatsAtLevel(_currentLevel);
                _currentStats.CurrentHP = _currentStats.MaxHP;
                _currentStats.CurrentMP = _currentStats.MaxMP;
            }
            
            OnLevelUp?.Invoke();
            Debug.Log($"{gameObject.name} leveled up to level {_currentLevel}!");
        }

        protected virtual int CalculateExperienceToNextLevel(int level)
        {
            return Mathf.FloorToInt(100 * Mathf.Pow(1.5f, level - 1));
        }

        public virtual void EquipItem(EquipmentDataSO equipment)
        {
            if (equipment == null)
            {
                return;
            }
            
            // 检查是否可以装备
            if (!equipment.CanEquip(_characterData.CharacterClass, _currentLevel))
            {
                Debug.Log($"Cannot equip {equipment.DisplayName}");
                return;
            }
            
            // TODO: 实现装备槽位系统
            RecalculateBonusStats();
        }

        public virtual void UnequipItem(EquipmentSlot slot)
        {
            // TODO: 实现装备槽位系统
            RecalculateBonusStats();
        }

        protected virtual void RecalculateBonusStats()
        {
            _bonusStats = new CharacterStats();
            
            // 添加装备加成
            // TODO: 遍历所有装备并添加加成
            
            // 添加状态效果加成
            foreach (var condition in _activeConditions)
            {
                switch (condition.ConditionType)
                {
                    case ConditionType.Hasted:
                        _bonusStats.Speed += 3;
                        break;
                    case ConditionType.Slowed:
                        _bonusStats.Speed -= 2;
                        break;
                    case ConditionType.Inspired:
                        _bonusStats.Attack += 5;
                        break;
                    case ConditionType.Weakened:
                        _bonusStats.Attack -= 3;
                        break;
                }
            }
        }

        public virtual void Die()
        {
            _isAlive = false;
            OnDeath?.Invoke();
            
            // 从网格中移除
            GridCell currentCell = GridManager.Instance.GetCell(_gridPosition);
            if (currentCell != null)
            {
                currentCell.SetUnit(null);
            }
            
            // 从回合管理器中移除
            if (TurnSystem.TurnManager.Instance != null)
            {
                TurnSystem.TurnManager.Instance.UnregisterUnit(this);
            }
            
            Debug.Log($"{gameObject.name} has died!");
        }

        public virtual void Revive()
        {
            _isAlive = true;
            CurrentHP = Mathf.FloorToInt(MaxHP * 0.5f);
            CurrentMP = Mathf.FloorToInt(MaxMP * 0.5f);
            _activeConditions.Clear();
            
            // 重新注册到回合管理器
            if (TurnSystem.TurnManager.Instance != null)
            {
                TurnSystem.TurnManager.Instance.RegisterUnit(this);
            }
        }

        public virtual List<SkillInstance> GetAvailableSkills()
        {
            List<SkillInstance> availableSkills = new List<SkillInstance>();
            
            if (_basicAttack != null)
            {
                availableSkills.Add(_basicAttack);
            }
            
            foreach (var skill in _skills)
            {
                if (skill.CanUse(this))
                {
                    availableSkills.Add(skill);
                }
            }
            
            return availableSkills;
        }

        public virtual UnitSaveData GetSaveData()
        {
            UnitSaveData saveData = new UnitSaveData
            {
                InstanceId = GetInstanceID(),
                CharacterDataId = _characterData != null ? _characterData.Id : "",
                DisplayName = _characterData != null ? _characterData.DisplayName : gameObject.name,
                Position = _gridPosition,
                Team = _team,
                Class = _characterData != null ? _characterData.CharacterClass : CharacterClass.Warrior,
                Level = _currentLevel,
                Experience = _currentExperience,
                ExperienceToNextLevel = _experienceToNextLevel,
                MaxHP = MaxHP,
                CurrentHP = CurrentHP,
                MaxMP = MaxMP,
                CurrentMP = CurrentMP,
                Attack = Attack,
                Defense = Defense,
                MagicAttack = MagicAttack,
                MagicDefense = MagicDefense,
                Speed = Speed,
                MoveRange = MoveRange,
                AttackRange = AttackRange,
                IsAlive = _isAlive,
                HasMoved = _hasMoved,
                HasActed = _hasActed,
                PositionX = transform.position.x,
                PositionY = transform.position.y,
                PositionZ = transform.position.z
            };

            if (_activeConditions != null && _activeConditions.Count > 0)
            {
                saveData.Conditions = new List<ConditionSaveData>();
                foreach (var condition in _activeConditions)
                {
                    saveData.Conditions.Add(new ConditionSaveData
                    {
                        ConditionType = (int)condition.ConditionType,
                        Duration = condition.Duration,
                        StackCount = 1
                    });
                }
            }

            if (_skills != null && _skills.Count > 0)
            {
                saveData.Skills = new List<SkillSaveData>();
                foreach (var skill in _skills)
                {
                    if (skill != null && skill.SkillData != null)
                    {
                        saveData.Skills.Add(new SkillSaveData
                        {
                            SkillDataId = skill.SkillData.Id,
                            SkillName = skill.SkillData.DisplayName,
                            Level = skill.Level,
                            CurrentCooldown = skill.CurrentCooldown,
                            Experience = skill.Experience,
                            IsBasicAttack = false
                        });
                    }
                }
            }

            if (_basicAttack != null && _basicAttack.SkillData != null)
            {
                if (saveData.Skills == null)
                {
                    saveData.Skills = new List<SkillSaveData>();
                }
                saveData.Skills.Add(new SkillSaveData
                {
                    SkillDataId = _basicAttack.SkillData.Id,
                    SkillName = _basicAttack.SkillData.DisplayName,
                    Level = _basicAttack.Level,
                    CurrentCooldown = _basicAttack.CurrentCooldown,
                    Experience = _basicAttack.Experience,
                    IsBasicAttack = true
                });
            }

            AIController aiController = GetComponent<AIController>();
            if (aiController != null)
            {
                saveData.AIControllerData = new AIControllerSaveData
                {
                    AIType = (int)aiController.AIType
                };
            }

            return saveData;
        }

        public virtual void LoadSaveData(UnitSaveData saveData, Dictionary<string, CharacterDataSO> characterDataLookup, Dictionary<string, SkillDataSO> skillDataLookup)
        {
            if (saveData == null)
            {
                return;
            }

            if (characterDataLookup != null && !string.IsNullOrEmpty(saveData.CharacterDataId))
            {
                if (characterDataLookup.TryGetValue(saveData.CharacterDataId, out var data))
                {
                    _characterData = data;
                }
            }

            _team = saveData.Team;
            _gridPosition = saveData.Position;
            _currentLevel = saveData.Level;
            _currentExperience = saveData.Experience;
            _experienceToNextLevel = saveData.ExperienceToNextLevel;

            _currentStats.MaxHP = saveData.MaxHP;
            _currentStats.CurrentHP = saveData.CurrentHP;
            _currentStats.MaxMP = saveData.MaxMP;
            _currentStats.CurrentMP = saveData.CurrentMP;
            _currentStats.Attack = saveData.Attack;
            _currentStats.Defense = saveData.Defense;
            _currentStats.MagicAttack = saveData.MagicAttack;
            _currentStats.MagicDefense = saveData.MagicDefense;
            _currentStats.Speed = saveData.Speed;
            _currentStats.MoveRange = saveData.MoveRange;
            _currentStats.AttackRange = saveData.AttackRange;

            _isAlive = saveData.IsAlive;
            _hasMoved = saveData.HasMoved;
            _hasActed = saveData.HasActed;

            transform.position = new Vector3(saveData.PositionX, saveData.PositionY, saveData.PositionZ);

            _activeConditions.Clear();
            if (saveData.Conditions != null)
            {
                foreach (var condData in saveData.Conditions)
                {
                    _activeConditions.Add(new ActiveCondition((ConditionType)condData.ConditionType, condData.Duration));
                }
            }

            _skills.Clear();
            _basicAttack = null;
            
            if (saveData.Skills != null && skillDataLookup != null)
            {
                foreach (var skillData in saveData.Skills)
                {
                    if (!string.IsNullOrEmpty(skillData.SkillDataId) && skillDataLookup.TryGetValue(skillData.SkillDataId, out var skill))
                    {
                        SkillInstance instance = new SkillInstance(skill, skillData.Level);
                        instance.SetCooldown(skillData.CurrentCooldown);
                        
                        if (skillData.IsBasicAttack)
                        {
                            _basicAttack = instance;
                        }
                        else
                        {
                            _skills.Add(instance);
                        }
                    }
                }
            }

            if (!_isAlive)
            {
                GridCell currentCell = GridManager.Instance.GetCell(_gridPosition);
                if (currentCell != null)
                {
                    currentCell.SetUnit(null);
                }
            }
        }

        public virtual void UseMove()
        {
            _hasMoved = true;
        }

        public virtual void UseAction()
        {
            _hasActed = true;
        }

        public virtual void EndTurn()
        {
            _hasMoved = true;
            _hasActed = true;
        }
    }

    [System.Serializable]
    public class ActiveCondition
    {
        public ConditionType ConditionType;
        public int Duration;

        public ActiveCondition(ConditionType type, int duration)
        {
            ConditionType = type;
            Duration = duration;
        }
    }
}
