using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Combat;
using System.Collections.Generic;

namespace TurnBasedTactics.Combat
{
    public class CombatRangeManager : MonoBehaviour
    {
        public static CombatRangeManager Instance;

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

        public List<GridCell> GetSelectableTargets(
            GridPosition casterPosition,
            SkillDataSO skillData,
            Character.Character caster = null)
        {
            List<GridCell> targets = new List<GridCell>();

            if (skillData == null)
                return targets;

            switch (skillData.TargetType)
            {
                case SkillTargetType.Single:
                case SkillTargetType.Area:
                    targets = GetRangeTargets(casterPosition, skillData);
                    break;

                case SkillTargetType.Line:
                    targets = GetLineTargets(casterPosition, skillData);
                    break;

                case SkillTargetType.Self:
                    targets = GetSelfTarget(casterPosition);
                    break;

                case SkillTargetType.AllAllies:
                    targets = GetAllTeamTargets(casterPosition, caster, Team.Player);
                    break;

                case SkillTargetType.AllEnemies:
                    targets = GetAllTeamTargets(casterPosition, caster, Team.Enemy);
                    break;
            }

            if (skillData.RequiresLineOfSight && targets.Count > 0)
            {
                targets = RangeCalculator.FilterByLineOfSight(
                    casterPosition,
                    targets,
                    skillData.CheckTerrainForLOS,
                    skillData.CheckUnitsForLOS);
            }

            return targets;
        }

        public List<GridCell> GetAffectedTargets(
            GridPosition casterPosition,
            GridPosition targetPosition,
            SkillDataSO skillData)
        {
            List<GridCell> affectedCells = new List<GridCell>();

            if (skillData == null)
                return affectedCells;

            switch (skillData.TargetType)
            {
                case SkillTargetType.Single:
                case SkillTargetType.Self:
                    GridCell singleCell = GridManager.Instance.GetCell(targetPosition);
                    if (singleCell != null)
                    {
                        affectedCells.Add(singleCell);
                    }
                    break;

                case SkillTargetType.Area:
                    affectedCells = RangeCalculator.GetAreaEffectCells(
                        casterPosition,
                        targetPosition,
                        skillData.AreaOfEffect,
                        skillData.AreaEffectShape,
                        casterPosition);
                    break;

                case SkillTargetType.Line:
                    affectedCells = RangeCalculator.GetLineBetween(
                        casterPosition,
                        targetPosition,
                        skillData.LineShape,
                        false,
                        true);
                    break;

                case SkillTargetType.AllAllies:
                case SkillTargetType.AllEnemies:
                    affectedCells = GetSelectableTargets(casterPosition, skillData, null);
                    break;
            }

            return affectedCells;
        }

        public List<GridCell> GetSelectableTargetsForPreview(
            GridPosition casterPosition,
            SkillDataSO skillData,
            Character.Character caster = null)
        {
            List<GridCell> targets = GetSelectableTargets(casterPosition, skillData, caster);
            
            List<GridCell> previewTargets = new List<GridCell>();
            
            foreach (var cell in targets)
            {
                if (skillData.TargetType == SkillTargetType.Single)
                {
                    if (cell.IsOccupied)
                    {
                        previewTargets.Add(cell);
                    }
                }
                else if (skillData.TargetType == SkillTargetType.Area)
                {
                    previewTargets.Add(cell);
                }
                else
                {
                    previewTargets.Add(cell);
                }
            }

            return previewTargets;
        }

        public List<GridCell> GetAffectedTargetsForPreview(
            GridPosition casterPosition,
            GridPosition targetPosition,
            SkillDataSO skillData)
        {
            return GetAffectedTargets(casterPosition, targetPosition, skillData);
        }

        public bool IsValidTarget(
            GridPosition casterPosition,
            GridPosition targetPosition,
            SkillDataSO skillData,
            Character.Character caster = null)
        {
            List<GridCell> validTargets = GetSelectableTargets(casterPosition, skillData, caster);
            
            GridCell targetCell = GridManager.Instance.GetCell(targetPosition);
            if (targetCell == null)
                return false;

            return validTargets.Contains(targetCell);
        }

        private List<GridCell> GetRangeTargets(GridPosition casterPosition, SkillDataSO skillData)
        {
            return RangeCalculator.GetCellsInRange(
                casterPosition,
                skillData.Range,
                skillData.RangeShape,
                false,
                true);
        }

        private List<GridCell> GetLineTargets(GridPosition casterPosition, SkillDataSO skillData)
        {
            List<GridCell> targets = new List<GridCell>();

            GridPosition[] directions;
            
            switch (skillData.LineShape)
            {
                case LineShape.Straight:
                    directions = new GridPosition[]
                    {
                        new GridPosition(0, 1),
                        new GridPosition(0, -1),
                        new GridPosition(1, 0),
                        new GridPosition(-1, 0)
                    };
                    break;
                case LineShape.Diagonal:
                    directions = new GridPosition[]
                    {
                        new GridPosition(1, 1),
                        new GridPosition(1, -1),
                        new GridPosition(-1, 1),
                        new GridPosition(-1, -1)
                    };
                    break;
                default:
                    directions = new GridPosition[]
                    {
                        new GridPosition(0, 1),
                        new GridPosition(0, -1),
                        new GridPosition(1, 0),
                        new GridPosition(-1, 0),
                        new GridPosition(1, 1),
                        new GridPosition(1, -1),
                        new GridPosition(-1, 1),
                        new GridPosition(-1, -1)
                    };
                    break;
            }

            foreach (var dir in directions)
            {
                List<GridCell> lineCells = RangeCalculator.GetCellsInLine(
                    casterPosition,
                    dir,
                    skillData.Range,
                    skillData.LineShape,
                    false,
                    true);

                foreach (var cell in lineCells)
                {
                    if (!targets.Contains(cell))
                    {
                        targets.Add(cell);
                    }
                }
            }

            return targets;
        }

        private List<GridCell> GetSelfTarget(GridPosition casterPosition)
        {
            List<GridCell> targets = new List<GridCell>();
            GridCell selfCell = GridManager.Instance.GetCell(casterPosition);
            if (selfCell != null)
            {
                targets.Add(selfCell);
            }
            return targets;
        }

        private List<GridCell> GetAllTeamTargets(GridPosition casterPosition, Character.Character caster, Team targetTeam)
        {
            List<GridCell> targets = new List<GridCell>();

            if (caster == null)
                return targets;

            Team effectiveTargetTeam;
            if (targetTeam == Team.Player)
            {
                effectiveTargetTeam = caster.Team;
            }
            else
            {
                effectiveTargetTeam = caster.Team == Team.Player ? Team.Enemy : Team.Player;
            }

            if (TurnSystem.TurnManager.Instance != null)
            {
                List<Character.Character> allUnits = TurnSystem.TurnManager.Instance.AllUnits;
                
                foreach (var unit in allUnits)
                {
                    if (unit.Team == effectiveTargetTeam && unit.IsAlive)
                    {
                        GridCell cell = GridManager.Instance.GetCell(unit.GridPosition);
                        if (cell != null && !targets.Contains(cell))
                        {
                            targets.Add(cell);
                        }
                    }
                }
            }

            return targets;
        }

        public bool HasLineOfSight(GridPosition from, GridPosition to, SkillDataSO skillData)
        {
            if (skillData == null || !skillData.RequiresLineOfSight)
                return true;

            return RangeCalculator.HasLineOfSight(
                from,
                to,
                skillData.CheckTerrainForLOS,
                skillData.CheckUnitsForLOS);
        }

        public List<GridCell> GetSkillRangeForDisplay(
            GridPosition casterPosition,
            SkillDataSO skillData)
        {
            return RangeCalculator.GetCellsInRange(
                casterPosition,
                skillData.Range,
                skillData.RangeShape,
                false,
                true);
        }

        public List<GridCell> GetAreaEffectForDisplay(
            GridPosition targetPosition,
            SkillDataSO skillData,
            GridPosition casterPosition = default)
        {
            if (skillData.AreaOfEffect <= 0)
            {
                List<GridCell> singleCell = new List<GridCell>();
                GridCell cell = GridManager.Instance.GetCell(targetPosition);
                if (cell != null)
                    singleCell.Add(cell);
                return singleCell;
            }

            return RangeCalculator.GetAreaEffectCells(
                casterPosition,
                targetPosition,
                skillData.AreaOfEffect,
                skillData.AreaEffectShape,
                casterPosition);
        }

        public List<GridCell> GetLineEffectForDisplay(
            GridPosition casterPosition,
            GridPosition targetPosition,
            SkillDataSO skillData)
        {
            return RangeCalculator.GetLineBetween(
                casterPosition,
                targetPosition,
                skillData.LineShape,
                false,
                true);
        }
    }
}
