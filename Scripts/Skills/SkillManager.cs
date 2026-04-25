using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Combat;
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
        private List<GridCell> _selectableTargetCells = new List<GridCell>();
        private List<GridCell> _highlightedRangeCells = new List<GridCell>();
        private List<GridCell> _highlightedAreaCells = new List<GridCell>();
        private bool _isSelectingTargets = false;

        public event Action<SkillInstance> OnSkillSelected;
        public event Action OnSkillDeselected;
        public event Action<List<GridCell>> OnRangeHighlighted;
        public event Action<List<GridCell>> OnTargetCellsHighlighted;
        public event Action<List<GridCell>> OnAreaEffectHighlighted;
        public event Action<Character.Character, SkillInstance, List<GridCell>> OnSkillUsed;

        public Character.Character SelectedCaster => _selectedCaster;
        public SkillInstance SelectedSkill => _selectedSkill;
        public List<GridCell> SelectableTargetCells => _selectableTargetCells;
        public List<GridCell> HighlightedRangeCells => _highlightedRangeCells;
        public List<GridCell> HighlightedAreaCells => _highlightedAreaCells;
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

            CalculateRangesAndTargets();

            OnSkillSelected?.Invoke(skill);
            OnRangeHighlighted?.Invoke(_highlightedRangeCells);
            OnTargetCellsHighlighted?.Invoke(_selectableTargetCells);

            Debug.Log($"Selected skill: {skill.SkillData.DisplayName}");
        }

        public void DeselectSkill()
        {
            _selectedCaster = null;
            _selectedSkill = null;
            _isSelectingTargets = false;
            _selectableTargetCells.Clear();
            _highlightedRangeCells.Clear();
            _highlightedAreaCells.Clear();

            OnSkillDeselected?.Invoke();

            Debug.Log("Deselected skill");
        }

        private void CalculateRangesAndTargets()
        {
            if (_selectedCaster == null || _selectedSkill == null)
            {
                return;
            }

            _selectableTargetCells.Clear();
            _highlightedRangeCells.Clear();
            _highlightedAreaCells.Clear();

            SkillDataSO skillData = _selectedSkill.SkillData;
            GridPosition casterPos = _selectedCaster.GridPosition;

            if (CombatRangeManager.Instance != null)
            {
                _selectableTargetCells = CombatRangeManager.Instance.GetSelectableTargetsForPreview(
                    casterPos,
                    skillData,
                    _selectedCaster);

                _highlightedRangeCells = CombatRangeManager.Instance.GetSkillRangeForDisplay(
                    casterPos,
                    skillData);

                FilterTargetsBySkillType();
            }
            else
            {
                Debug.LogError("CombatRangeManager not found!");
            }
        }

        private void FilterTargetsBySkillType()
        {
            if (_selectedSkill == null || _selectedCaster == null)
            {
                return;
            }

            List<GridCell> filteredTargets = new List<GridCell>();
            SkillDataSO skillData = _selectedSkill.SkillData;

            switch (skillData.TargetType)
            {
                case SkillTargetType.Single:
                case SkillTargetType.Area:
                case SkillTargetType.Line:
                    foreach (var cell in _selectableTargetCells)
                    {
                        switch (skillData.SkillType)
                        {
                            case SkillType.Attack:
                            case SkillType.Debuff:
                                if (cell.IsOccupied && cell.Unit.Team != _selectedCaster.Team)
                                {
                                    filteredTargets.Add(cell);
                                }
                                else if (skillData.TargetType == SkillTargetType.Area || 
                                         skillData.TargetType == SkillTargetType.Line)
                                {
                                    filteredTargets.Add(cell);
                                }
                                break;

                            case SkillType.Healing:
                            case SkillType.Buff:
                                if (cell.IsOccupied && cell.Unit.Team == _selectedCaster.Team)
                                {
                                    filteredTargets.Add(cell);
                                }
                                else if (skillData.TargetType == SkillTargetType.Area)
                                {
                                    filteredTargets.Add(cell);
                                }
                                break;

                            case SkillType.Utility:
                                filteredTargets.Add(cell);
                                break;
                        }
                    }
                    break;

                case SkillTargetType.Self:
                case SkillTargetType.AllAllies:
                case SkillTargetType.AllEnemies:
                    filteredTargets = _selectableTargetCells;
                    break;
            }

            _selectableTargetCells = filteredTargets;
        }

        public bool IsValidTarget(GridCell targetCell)
        {
            if (!_isSelectingTargets || _selectedSkill == null)
            {
                return false;
            }

            if (targetCell == null)
            {
                return false;
            }

            return _selectableTargetCells.Contains(targetCell);
        }

        public void PreviewAreaEffect(GridCell targetCell)
        {
            if (!_isSelectingTargets || _selectedSkill == null)
            {
                return;
            }

            if (!IsValidTarget(targetCell))
            {
                _highlightedAreaCells.Clear();
                OnAreaEffectHighlighted?.Invoke(_highlightedAreaCells);
                return;
            }

            _highlightedAreaCells = CalculateAreaEffectTargets(targetCell);
            OnAreaEffectHighlighted?.Invoke(_highlightedAreaCells);
        }

        private List<GridCell> CalculateAreaEffectTargets(GridCell targetCell)
        {
            if (_selectedSkill == null || _selectedCaster == null)
            {
                return new List<GridCell>();
            }

            List<GridCell> affectedCells = new List<GridCell>();

            if (CombatRangeManager.Instance != null)
            {
                affectedCells = CombatRangeManager.Instance.GetAffectedTargetsForPreview(
                    _selectedCaster.GridPosition,
                    targetCell.Position,
                    _selectedSkill.SkillData);
            }

            return affectedCells;
        }

        public List<GridCell> GetAffectedTargets(GridCell targetCell)
        {
            if (_selectedSkill == null || _selectedCaster == null)
            {
                return new List<GridCell>();
            }

            List<GridCell> affectedTargets = new List<GridCell>();

            if (CombatRangeManager.Instance != null)
            {
                affectedTargets = CombatRangeManager.Instance.GetAffectedTargets(
                    _selectedCaster.GridPosition,
                    targetCell.Position,
                    _selectedSkill.SkillData);
            }

            return affectedTargets;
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

            if (_selectedSkill.SkillData.RequiresLineOfSight)
            {
                if (CombatRangeManager.Instance != null)
                {
                    bool hasLOS = CombatRangeManager.Instance.HasLineOfSight(
                        _selectedCaster.GridPosition,
                        targetCell.Position,
                        _selectedSkill.SkillData);

                    if (!hasLOS)
                    {
                        Debug.Log("No line of sight to target!");
                        return false;
                    }
                }
            }

            List<GridCell> affectedTargets = GetAffectedTargets(targetCell);

            bool success = _selectedSkill.Use(_selectedCaster, affectedTargets);

            if (success)
            {
                _selectedCaster.SetHasActed(true);

                PlaySkillEffects(affectedTargets);

                OnSkillUsed?.Invoke(_selectedCaster, _selectedSkill, affectedTargets);

                Debug.Log($"{_selectedCaster.gameObject.name} used {_selectedSkill.SkillData.DisplayName} on {affectedTargets.Count} targets!");
            }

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

            if (unit.BasicAttack != null)
            {
                unit.BasicAttack.ReduceCooldown();
            }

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

            int totalDamage = baseDamage + Mathf.FloorToInt(attackPower * 0.5f);
            int actualDamage = Mathf.Max(1, totalDamage - defensePower);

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
            int healingBonus = Mathf.FloorToInt(healer.MagicAttack * 0.3f);

            return baseHealing + healingBonus;
        }

        public void ClearAllHighlights()
        {
            _highlightedRangeCells.Clear();
            _highlightedAreaCells.Clear();
        }
    }
}
