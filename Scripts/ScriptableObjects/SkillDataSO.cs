using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Combat;
using System.Collections.Generic;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewSkill", menuName = "TurnBasedTactics/Skill Data")]
    public class SkillDataSO : BaseSO
    {
        [Header("技能类型")]
        [SerializeField] private SkillType _skillType;
        [SerializeField] private SkillTargetType _targetType;
        
        [Header("范围形状配置")]
        [SerializeField] private RangeShape _rangeShape = RangeShape.Diamond;
        [SerializeField] private AreaEffectShape _areaEffectShape = AreaEffectShape.Diamond;
        [SerializeField] private LineShape _lineShape = LineShape.AnyDirection;
        
        [Header("视线检测配置")]
        [SerializeField] private bool _requiresLineOfSight = true;
        [SerializeField] private bool _checkTerrainForLOS = true;
        [SerializeField] private bool _checkUnitsForLOS = true;
        
        [Header("技能参数")]
        [SerializeField] private int _mpCost = 0;
        [SerializeField] private int _cooldown = 0;
        [SerializeField] private int _range = 1;
        [SerializeField] private int _areaOfEffect = 0;
        
        [Header("技能效果")]
        [SerializeField] private int _baseDamage = 0;
        [SerializeField] private int _baseHealing = 0;
        [SerializeField] private bool _isMagicDamage = false;
        [SerializeField] private CharacterStats _statsModifier;
        
        [Header("状态效果")]
        [SerializeField] private List<ConditionEffect> _appliedConditions;
        
        [Header("技能升级")]
        [SerializeField] private int _skillLevel = 1;
        [SerializeField] private int _maxSkillLevel = 5;
        [SerializeField] private int _experienceToNextLevel = 100;
        [SerializeField] private SkillUpgradeData _upgradePerLevel;
        
        [Header("视觉效果")]
        [SerializeField] private GameObject _skillEffectPrefab;
        [SerializeField] private Sprite _skillIcon;
        [SerializeField] private Color _skillColor;

        public SkillType SkillType => _skillType;
        public SkillTargetType TargetType => _targetType;
        public RangeShape RangeShape => _rangeShape;
        public AreaEffectShape AreaEffectShape => _areaEffectShape;
        public LineShape LineShape => _lineShape;
        public bool RequiresLineOfSight => _requiresLineOfSight;
        public bool CheckTerrainForLOS => _checkTerrainForLOS;
        public bool CheckUnitsForLOS => _checkUnitsForLOS;
        public int MPCost => _mpCost;
        public int Cooldown => _cooldown;
        public int Range => _range;
        public int AreaOfEffect => _areaOfEffect;
        public int BaseDamage => _baseDamage;
        public int BaseHealing => _baseHealing;
        public bool IsMagicDamage => _isMagicDamage;
        public CharacterStats StatsModifier => _statsModifier;
        public List<ConditionEffect> AppliedConditions => _appliedConditions;
        public int SkillLevel => _skillLevel;
        public int MaxSkillLevel => _maxSkillLevel;
        public int ExperienceToNextLevel => _experienceToNextLevel;
        public SkillUpgradeData UpgradePerLevel => _upgradePerLevel;
        public GameObject SkillEffectPrefab => _skillEffectPrefab;
        public Sprite SkillIcon => _skillIcon;
        public Color SkillColor => _skillColor;

        public SkillDataSO GetSkillAtLevel(int level)
        {
            SkillDataSO upgradedSkill = Instantiate(this);
            for (int i = 1; i < level; i++)
            {
                upgradedSkill._baseDamage += _upgradePerLevel.DamagePerLevel;
                upgradedSkill._baseHealing += _upgradePerLevel.HealingPerLevel;
                upgradedSkill._mpCost += _upgradePerLevel.MPCostPerLevel;
                upgradedSkill._range += _upgradePerLevel.RangePerLevel;
                upgradedSkill._areaOfEffect += _upgradePerLevel.AreaPerLevel;
            }
            upgradedSkill._skillLevel = level;
            return upgradedSkill;
        }
    }

    [System.Serializable]
    public struct ConditionEffect
    {
        public ConditionType ConditionType;
        public int Duration;
        public int Chance;
    }

    [System.Serializable]
    public struct SkillUpgradeData
    {
        public int DamagePerLevel;
        public int HealingPerLevel;
        public int MPCostPerLevel;
        public int RangePerLevel;
        public int AreaPerLevel;
    }
}
