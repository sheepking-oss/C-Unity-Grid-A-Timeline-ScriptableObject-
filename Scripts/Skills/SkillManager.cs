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
    public class SkillManager : MonoBehaviour
    {
        public static SkillManager Instance;

        [Header("技能效果预制体")]
        [SerializeField] private GameObject _defaultDamageEffect;
        [SerializeField] private GameObject _defaultHealingEffect;

        private Character.Character _selectedCaster;
        private SkillInstance _selectedSkill;
        private List<GridCell> _potentialTargets = new List<GridCell>();
        private bool _isSelectingTargets = false;

        public event Action<SkillInstance> OnSkillSelected;
        public event Action OnSkillDeselected;
        public event Action<List<GridCell>> OnTargetsHighlighted;
        public event Action<Character.Character, SkillInstance, List<GridCell>> OnSkillUsed;

        public Character.Character SelectedCaster => _selectedCaster;
        public SkillInstance SelectedSkill => _selectedSkill;
        public List<GridCell> PotentialTargets => _potentialTargets;
        public bool IsSelectingTargets => _isSelectingTargets;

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

        public void SelectSkill(Character.Character caster, SkillInstance skill)
        {
            if (caster == null || skill == null)
            {
                return;
            }

            if (!skill.CanUse(caster))
            {
                Debug.Log($"Cannot use skill: {skill.SkillData.DisplayName}");
                return;
            }

            _selectedCaster = caster;
            _selectedSkill = skill;
            _isSelectingTargets = true;

            // 计算可用目标
            CalculatePotentialTargets();

            OnSkillSelected?.Invoke(skill);
            OnTargetsHighlighted?.Invoke(_potentialTargets);

            Debug.Log($"Selected skill: {skill.SkillData.DisplayName}");
        }

        public void DeselectSkill()
        {
            _selectedCaster = null;
            _selectedSkill = null;
            _isSelectingTargets = false;
            _potentialTargets.Clear();

            OnSkillDeselected?.Invoke();

            Debug.Log("Deselected skill");
        }

        private void CalculatePotentialTargets()
        {
            if (_selectedCaster == null || _selectedSkill == null)
            {
                return;
            }

            _potentialTargets.Clear();

            GridPosition casterPosition = _selectedCaster.GridPosition;
            SkillDataSO skillData = _selectedSkill.SkillData;

            switch (skillData.TargetType)
            {
                case SkillTargetType.Single:
                    // 单体目标：范围内所有有效目标
                    _potentialTargets = Pathfinding.Instance.GetSkillTargetCells(
                        casterPosition, skillData, _selectedCaster);
                    break;

                case SkillTargetType.Area:
                    // 范围目标：先选择中心点，然后计算范围内所有目标
                    _potentialTargets = Pathfinding.Instance.GetSkillTargetCells(
                        casterPosition, skillData, _selectedCaster);
                    break;

                case SkillTargetType.Line:
                    // 直线目标：所有直线方向
                    _potentialTargets = Pathfinding.Instance.GetSkillTargetCells(
                        casterPosition, skillData, _selectedCaster);
                    break;

                case SkillTargetType.Self:
                    // 自身目标
                    GridCell selfCell = GridManager.Instance.GetCell(casterPosition);
                    if (selfCell != null)
                    {
                        _potentialTargets.Add(selfCell);
                    }
                    break;

                case SkillTargetType.AllAllies:
                case SkillTargetType.AllEnemies:
                    // 所有目标：不需要选择
                    _potentialTargets = Pathfinding.Instance.GetSkillTargetCells(
                        casterPosition, skillData, _selectedCaster);
                    break;
            }

            // 过滤无效目标
            FilterTargets();
        }

        private void FilterTargets()
        {
            if (_selectedSkill == null || _selectedCaster == null)
            {
                return;
            }

            List<GridCell> filteredTargets = new List<GridCell>();
            SkillDataSO skillData = _selectedSkill.SkillData;

            foreach (var cell in _potentialTargets)
            {
                switch (skillData.SkillType)
                {
                    case SkillType.Attack:
                    case SkillType.Debuff:
                        // 攻击和减益技能：只能对敌方使用
                        if (cell.IsOccupied && cell.Unit.Team != _selectedCaster.Team)
                        {
                            filteredTargets.Add(cell);
                        }
                        break;

                    case SkillType.Healing:
                    case SkillType.Buff:
                        // 治疗和增益技能：只能对友方使用
                        if (cell.IsOccupied && cell.Unit.Team == _selectedCaster.Team)
                        {
                            filteredTargets.Add(cell);
                        }
                        break;

                    case SkillType.Utility:
                        // 工具技能：视情况而定
                        filteredTargets.Add(cell);
                        break;
                }
            }

            _potentialTargets = filteredTargets;
        }

        public bool IsValidTarget(GridCell targetCell)
        {
            if (!_isSelectingTargets || _selectedSkill == null)
            {
                return false;
            }

            return _potentialTargets.Contains(targetCell);
        }

        public List<GridCell> GetAffectedTargets(GridCell targetCell)
        {
            if (_selectedSkill == null)
            {
                return new List<GridCell>();
            }

            List<GridCell> affectedTargets = new List<GridCell>();
            SkillDataSO skillData = _selectedSkill.SkillData;

            switch (skillData.TargetType)
            {
                case SkillTargetType.Single:
                case SkillTargetType.Self:
                    affectedTargets.Add(targetCell);
                    break;

                case SkillTargetType.Area:
                    // 范围攻击：计算以目标为中心的范围内所有目标
                    affectedTargets = GridManager.Instance.GetCellsInRange(
                        targetCell.Position, skillData.AreaOfEffect, true);
                    break;

                case SkillTargetType.Line:
                    // 直线攻击：计算从施法者到目标的直线上所有目标
                    affectedTargets = GetLineTargets(targetCell);
                    break;

                case SkillTargetType.AllAllies:
                case SkillTargetType.AllEnemies:
                    affectedTargets = _potentialTargets;
                    break;
            }

            return affectedTargets;
        }

        private List<GridCell> GetLineTargets(GridCell targetCell)
        {
            List<GridCell> lineTargets = new List<GridCell>();
            
            if (_selectedCaster == null)
            {
                return lineTargets;
            }

            GridPosition startPos = _selectedCaster.GridPosition;
            GridPosition endPos = targetCell.Position;

            // 计算方向
            int dx = Math.Abs(endPos.X - startPos.X);
            int dy = Math.Abs(endPos.Y - startPos.Y);

            int sx = startPos.X < endPos.X ? 1 : -1;
            int sy = startPos.Y < endPos.Y ? 1 : -1;
            int err = dx - dy;

            GridPosition currentPos = startPos;

            while (true)
            {
                GridCell cell = GridManager.Instance.GetCell(currentPos);
                if (cell != null)
                {
                    lineTargets.Add(cell);
                }

                if (currentPos == endPos)
                {
                    break;
                }

                int e2 = 2 * err;

                if (e2 > -dy)
                {
                    err -= dy;
                    currentPos.X += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    currentPos.Y += sy;
                }
            }

            return lineTargets;
        }

        public bool ExecuteSkill(GridCell targetCell)
        {
            if (!_isSelectingTargets || _selectedCaster == null || _selectedSkill == null)
            {
                return false;
            }

            if (!IsValidTarget(targetCell))
            {
                Debug.Log("Invalid target!");
                return false;
            }

            // 获取所有受影响的目标
            List<GridCell> affectedTargets = GetAffectedTargets(targetCell);

            // 使用技能
            bool success = _selectedSkill.Use(_selectedCaster, affectedTargets);

            if (success)
            {
                // 标记施法者已行动
                _selectedCaster.SetHasActed(true);

                // 播放技能效果
                PlaySkillEffects(affectedTargets);

                OnSkillUsed?.Invoke(_selectedCaster, _selectedSkill, affectedTargets);

                Debug.Log($"{_selectedCaster.gameObject.name} used {_selectedSkill.SkillData.DisplayName}!");
            }

            // 取消选择技能
            DeselectSkill();

            return success;
        }

        private void PlaySkillEffects(List<GridCell> targets)
        {
            if (_selectedSkill == null)
            {
                return;
            }

            SkillDataSO skillData = _selectedSkill.SkillData;
            GameObject effectPrefab = skillData.SkillEffectPrefab;

            if (effectPrefab == null)
            {
                // 使用默认效果
                switch (skillData.SkillType)
                {
                    case SkillType.Attack:
                    case SkillType.Debuff:
                        effectPrefab = _defaultDamageEffect;
                        break;
                    case SkillType.Healing:
                    case SkillType.Buff:
                        effectPrefab = _defaultHealingEffect;
                        break;
                }
            }

            if (effectPrefab != null)
            {
                foreach (var cell in targets)
                {
                    Vector3 worldPos = GridManager.Instance.GetWorldPosition(cell.Position);
                    Instantiate(effectPrefab, worldPos, Quaternion.identity);
                }
            }
        }

        public void ReduceAllCooldowns(Character.Character unit)
        {
            if (unit == null)
            {
                return;
            }

            // 减少基本攻击冷却（如果有）
            if (unit.BasicAttack != null)
            {
                unit.BasicAttack.ReduceCooldown();
            }

            // 减少所有技能冷却
            foreach (var skill in unit.Skills)
            {
                skill.ReduceCooldown();
            }
        }

        public void ResetAllCooldowns(Character.Character unit)
        {
            if (unit == null)
            {
                return;
            }

            if (unit.BasicAttack != null)
            {
                unit.BasicAttack.ResetCooldown();
            }

            foreach (var skill in unit.Skills)
            {
                skill.ResetCooldown();
            }
        }

        public int CalculateDamage(Character.Character attacker, Character.Character defender, SkillInstance skill)
        {
            if (skill == null)
            {
                return 0;
            }

            int baseDamage = skill.ActualDamage;
            int attackPower = skill.SkillData.IsMagicDamage ? attacker.MagicAttack : attacker.Attack;
            int defensePower = skill.SkillData.IsMagicDamage ? defender.MagicDefense : defender.Defense;

            // 计算伤害
            int totalDamage = baseDamage + Mathf.FloorToInt(attackPower * 0.5f);
            int actualDamage = Mathf.Max(1, totalDamage - defensePower);

            // 检查地形加成
            GridCell attackerCell = GridManager.Instance.GetCell(attacker.GridPosition);
            GridCell defenderCell = GridManager.Instance.GetCell(defender.GridPosition);

            if (attackerCell != null)
            {
                actualDamage += attackerCell.GetAttackBonus();
            }

            if (defenderCell != null)
            {
                actualDamage = Mathf.Max(1, actualDamage - defenderCell.GetDefenseBonus());
            }

            return actualDamage;
        }

        public int CalculateHealing(Character.Character healer, Character.Character target, SkillInstance skill)
        {
            if (skill == null)
            {
                return 0;
            }

            int baseHealing = skill.ActualHealing;
            
            // 治疗者加成
            int healingBonus = Mathf.FloorToInt(healer.MagicAttack * 0.3f);
            
            return baseHealing + healingBonus;
        }
    }
}
