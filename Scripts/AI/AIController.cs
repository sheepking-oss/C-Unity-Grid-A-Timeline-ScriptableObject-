using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.AI
{
    public class AIController : MonoBehaviour
    {
        [Header("AI配置")]
        [SerializeField] private AIType _aiType = AIType.Aggressive;
        [SerializeField] private float _aggressiveness = 0.7f;
        [SerializeField] private float _selfPreservation = 0.5f;
        [SerializeField] private float _supportPriority = 0.3f;
        
        [Header("高级配置")]
        [SerializeField] private bool _allowAlternativePaths = true;
        [SerializeField] private bool _allowForcedDisplacement = true;
        [SerializeField] private bool _allowSwapWithAllies = true;
        [SerializeField] private int _maxDecisionRetries = 3;

        private Character.Character _unit;
        private List<Character.Character> _playerUnits;
        private List<Character.Character> _allyUnits;
        private int _currentRetryCount = 0;
        private AIAction _lastAction;

        public AIType AIType => _aiType;
        public Character.Character Unit => _unit;

        public void Initialize(Character.Character unit, AIType type = AIType.Aggressive)
        {
            _unit = unit;
            _aiType = type;
            _currentRetryCount = 0;
            _lastAction = AIAction.CreateWait();
            
            switch (_aiType)
            {
                case AIType.Aggressive:
                    _aggressiveness = 0.9f;
                    _selfPreservation = 0.3f;
                    _supportPriority = 0.1f;
                    break;
                case AIType.Defensive:
                    _aggressiveness = 0.4f;
                    _selfPreservation = 0.8f;
                    _supportPriority = 0.5f;
                    break;
                case AIType.Support:
                    _aggressiveness = 0.2f;
                    _selfPreservation = 0.6f;
                    _supportPriority = 0.9f;
                    break;
                case AIType.Balanced:
                    _aggressiveness = 0.6f;
                    _selfPreservation = 0.5f;
                    _supportPriority = 0.4f;
                    break;
                case AIType.Static:
                    _aggressiveness = 0.5f;
                    _selfPreservation = 0.5f;
                    _supportPriority = 0.3f;
                    break;
            }
        }

        public void SetTargets(List<Character.Character> playerUnits, List<Character.Character> allyUnits)
        {
            _playerUnits = playerUnits;
            _allyUnits = allyUnits;
        }

        public AIAction DecideAction()
        {
            if (_unit == null || !_unit.IsAlive)
            {
                return AIAction.CreateWait();
            }

            StuckDetectionResult stuckInfo = CheckStuckSituation();
            
            if (stuckInfo.IsStuck)
            {
                Debug.LogWarning($"{_unit.gameObject.name} detected stuck: {stuckInfo.StuckType}");
                
                AIAction stuckAction = HandleStuckSituation(stuckInfo);
                if (stuckAction.ActionType != AIActionType.Wait)
                {
                    _currentRetryCount = 0;
                    _lastAction = stuckAction;
                    return stuckAction;
                }
            }

            List<SkillInstance> availableSkills = _unit.GetAvailableSkills();

            List<Character.Character> attackableTargets = GetAttackableTargets();
            if (attackableTargets.Count > 0 && _unit.CanAct())
            {
                Character.Character bestTarget = SelectBestAttackTarget(attackableTargets);
                SkillInstance bestSkill = SelectBestSkill(bestTarget, availableSkills);
                
                GridCell targetCell = GridManager.Instance.GetCell(bestTarget.GridPosition);
                
                AIAction attackAction = AIAction.CreateAttackOnly(targetCell, bestSkill);
                
                if (ValidateAction(attackAction))
                {
                    _currentRetryCount = 0;
                    _lastAction = attackAction;
                    return attackAction;
                }
            }

            if (_unit.CanMove() && _aiType != AIType.Static)
            {
                List<GridCell> reachableCells = GetReachableCellsWithAdvancedPathfinding();

                if (reachableCells.Count > 0)
                {
                    GridCell bestPosition = SelectBestPosition(reachableCells);
                    
                    if (bestPosition != null)
                    {
                        List<Character.Character> targetsFromNewPos = GetTargetsFromPosition(bestPosition.Position);
                        
                        if (targetsFromNewPos.Count > 0 && _unit.CanAct())
                        {
                            Character.Character bestTarget = SelectBestAttackTarget(targetsFromNewPos);
                            SkillInstance bestSkill = SelectBestSkill(bestTarget, availableSkills);
                            
                            GridCell targetCell = GridManager.Instance.GetCell(bestTarget.GridPosition);
                            
                            AIAction moveAttackAction = AIAction.CreateMoveAndAttack(bestPosition, targetCell, bestSkill);
                            
                            if (ValidateAction(moveAttackAction))
                            {
                                _currentRetryCount = 0;
                                _lastAction = moveAttackAction;
                                return moveAttackAction;
                            }
                        }

                        if (_supportPriority > 0.5f)
                        {
                            Character.Character supportTarget = FindBestSupportTarget(bestPosition.Position);
                            if (supportTarget != null)
                            {
                                SkillInstance supportSkill = FindBestSupportSkill(supportTarget, availableSkills);
                                if (supportSkill != null)
                                {
                                    GridCell targetCell = GridManager.Instance.GetCell(supportTarget.GridPosition);
                                    
                                    AIAction moveSupportAction = AIAction.CreateMoveAndSupport(bestPosition, targetCell, supportSkill);
                                    
                                    if (ValidateAction(moveSupportAction))
                                    {
                                        _currentRetryCount = 0;
                                        _lastAction = moveSupportAction;
                                        return moveSupportAction;
                                    }
                                }
                            }
                        }

                        AIAction moveOnlyAction = AIAction.CreateMoveOnly(bestPosition);
                        
                        if (ValidateAction(moveOnlyAction))
                        {
                            _currentRetryCount = 0;
                            _lastAction = moveOnlyAction;
                            return moveOnlyAction;
                        }
                    }
                }
            }

            if (_unit.CanAct() && _supportPriority > 0.3f)
            {
                Character.Character supportTarget = FindBestSupportTarget(_unit.GridPosition);
                if (supportTarget != null)
                {
                    SkillInstance supportSkill = FindBestSupportSkill(supportTarget, availableSkills);
                    if (supportSkill != null)
                    {
                        GridCell targetCell = GridManager.Instance.GetCell(supportTarget.GridPosition);
                        
                        AIAction supportOnlyAction = AIAction.CreateSupportOnly(targetCell, supportSkill);
                        
                        if (ValidateAction(supportOnlyAction))
                        {
                            _currentRetryCount = 0;
                            _lastAction = supportOnlyAction;
                            return supportOnlyAction;
                        }
                    }
                }
            }

            _currentRetryCount = 0;
            _lastAction = AIAction.CreateWait();
            return _lastAction;
        }

        private StuckDetectionResult CheckStuckSituation()
        {
            if (AdvancedPathfinding.Instance != null)
            {
                return AdvancedPathfinding.Instance.DetectStuckSituation(_unit);
            }

            return new StuckDetectionResult { IsStuck = false };
        }

        private AIAction HandleStuckSituation(StuckDetectionResult stuckInfo)
        {
            if (_currentRetryCount >= _maxDecisionRetries)
            {
                Debug.LogWarning($"{_unit.gameObject.name} max retries reached, waiting");
                return AIAction.CreateWait();
            }

            _currentRetryCount++;

            if (AdvancedPathfinding.Instance != null && _allowForcedDisplacement)
            {
                GridCell currentCell = GridManager.Instance.GetCell(_unit.GridPosition);
                
                if (stuckInfo.StuckType == StuckType.SurroundedByAllies && _allowSwapWithAllies)
                {
                    GridPosition targetPos = FindBestTargetPosition();
                    GridCell targetCell = GridManager.Instance.GetCell(targetPos);
                    
                    if (targetCell == null)
                    {
                        targetCell = currentCell;
                    }

                    ForcedDisplacementResult displacement = AdvancedPathfinding.Instance.TryForceDisplacement(
                        _unit, targetCell, _allowSwapWithAllies);

                    if (displacement.Success)
                    {
                        GridCell newPosCell = GridManager.Instance.GetCell(displacement.NewPosition);
                        
                        if (displacement.DisplacementType == DisplacementType.SwapWithAlly && displacement.SwapTarget != null)
                        {
                            Debug.Log($"{_unit.gameObject.name} swapping with {displacement.SwapTarget.gameObject.name}");
                            ExecuteSwapWithAlly(displacement.SwapTarget);
                        }

                        return AIAction.CreateMoveOnly(newPosCell);
                    }
                }
            }

            return AIAction.CreateWait();
        }

        private void ExecuteSwapWithAlly(Character.Character ally)
        {
            GridCell myCell = GridManager.Instance.GetCell(_unit.GridPosition);
            GridCell allyCell = GridManager.Instance.GetCell(ally.GridPosition);

            if (myCell == null || allyCell == null)
            {
                return;
            }

            GridPosition myPos = _unit.GridPosition;
            GridPosition allyPos = ally.GridPosition;

            myCell.SetUnit(null);
            allyCell.SetUnit(null);

            _unit.SetPosition(allyPos);
            ally.SetPosition(myPos);

            myCell.SetUnit(ally);
            allyCell.SetUnit(_unit);

            Debug.Log($"{_unit.gameObject.name} swapped positions with {ally.gameObject.name}");
        }

        private bool ValidateAction(AIAction action)
        {
            if (action.ActionType == _lastAction.ActionType && _currentRetryCount > 0)
            {
                if (_lastAction.TargetPosition != null && action.TargetPosition != null)
                {
                    if (_lastAction.TargetPosition.Position == action.TargetPosition.Position)
                    {
                        return false;
                    }
                }

                if (_lastAction.AttackTarget != null && action.AttackTarget != null)
                {
                    if (_lastAction.AttackTarget.Position == action.AttackTarget.Position)
                    {
                        return false;
                    }
                }
            }

            if (action.ActionType == AIActionType.MoveAndAttack || 
                action.ActionType == AIActionType.MoveOnly ||
                action.ActionType == AIActionType.MoveAndSupport)
            {
                if (action.TargetPosition == null)
                {
                    return false;
                }

                if (action.TargetPosition.Position == _unit.GridPosition)
                {
                    return false;
                }

                if (!action.TargetPosition.CanBeStoppedOn(_unit))
                {
                    return false;
                }

                if (AdvancedPathfinding.Instance != null)
                {
                    PathfindingResult pathResult = AdvancedPathfinding.Instance.FindPathAdvanced(
                        _unit.GridPosition,
                        action.TargetPosition.Position,
                        _unit,
                        _allowAlternativePaths,
                        _allowForcedDisplacement);

                    if (pathResult.Status == PathfindingStatus.NoPathFound || 
                        pathResult.Status == PathfindingStatus.TargetBlocked ||
                        pathResult.Status == PathfindingStatus.InvalidPositions)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private List<GridCell> GetReachableCellsWithAdvancedPathfinding()
        {
            if (AdvancedPathfinding.Instance != null)
            {
                GridCell startCell = GridManager.Instance.GetCell(_unit.GridPosition);
                if (startCell != null)
                {
                    return AdvancedPathfinding.Instance.GetAllReachableCells(startCell, _unit);
                }
            }

            return Pathfinding.Instance.GetReachableCells(_unit.GridPosition, _unit.MoveRange, _unit);
        }

        private GridPosition FindBestTargetPosition()
        {
            List<Character.Character> attackableTargets = GetAttackableTargets();
            if (attackableTargets.Count > 0)
            {
                Character.Character bestTarget = SelectBestAttackTarget(attackableTargets);
                return bestTarget.GridPosition;
            }

            return _unit.GridPosition;
        }

        private List<Character.Character> GetAttackableTargets()
        {
            List<Character.Character> targets = new List<Character.Character>();

            if (_playerUnits == null)
            {
                return targets;
            }

            foreach (var playerUnit in _playerUnits)
            {
                if (!playerUnit.IsAlive)
                {
                    continue;
                }

                int distance = _unit.GridPosition.ManhattanDistance(playerUnit.GridPosition);
                if (distance <= _unit.AttackRange)
                {
                    targets.Add(playerUnit);
                }
            }

            return targets;
        }

        private List<Character.Character> GetTargetsFromPosition(GridPosition position)
        {
            List<Character.Character> targets = new List<Character.Character>();

            if (_playerUnits == null)
            {
                return targets;
            }

            foreach (var playerUnit in _playerUnits)
            {
                if (!playerUnit.IsAlive)
                {
                    continue;
                }

                int distance = position.ManhattanDistance(playerUnit.GridPosition);
                if (distance <= _unit.AttackRange)
                {
                    targets.Add(playerUnit);
                }
            }

            return targets;
        }

        private Character.Character SelectBestAttackTarget(List<Character.Character> targets)
        {
            if (targets == null || targets.Count == 0)
            {
                return null;
            }

            Character.Character bestTarget = null;
            float bestScore = float.MinValue;

            foreach (var target in targets)
            {
                float score = CalculateTargetScore(target);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = target;
                }
            }

            return bestTarget;
        }

        private float CalculateTargetScore(Character.Character target)
        {
            float score = 0f;

            float hpPercentage = (float)target.CurrentHP / target.MaxHP;
            score += (1f - hpPercentage) * 50f;

            int distance = _unit.GridPosition.ManhattanDistance(target.GridPosition);
            score -= distance * 2f;

            float threatLevel = CalculateThreatLevel(target);
            score += threatLevel * 30f;

            if (_aiType == AIType.Aggressive)
            {
                score *= 1.2f;
            }

            return score;
        }

        private float CalculateThreatLevel(Character.Character target)
        {
            float threat = 0f;

            threat += (float)target.Attack / 20f;
            threat += (float)target.MagicAttack / 20f;

            if (target.CharacterData != null)
            {
                switch (target.CharacterData.CharacterClass)
                {
                    case CharacterClass.Mage:
                        threat += 0.5f;
                        break;
                    case CharacterClass.Archer:
                        threat += 0.3f;
                        break;
                    case CharacterClass.Warrior:
                        threat += 0.2f;
                        break;
                    case CharacterClass.Healer:
                        threat += 0.4f;
                        break;
                }
            }

            return Mathf.Clamp01(threat);
        }

        private SkillInstance SelectBestSkill(Character.Character target, List<SkillInstance> skills)
        {
            if (skills == null || skills.Count == 0)
            {
                return null;
            }

            SkillInstance bestSkill = _unit.BasicAttack;

            foreach (var skill in skills)
            {
                if (skill == _unit.BasicAttack)
                {
                    continue;
                }

                if (!skill.CanUse(_unit))
                {
                    continue;
                }

                SkillType skillType = skill.SkillData.SkillType;
                
                if (skillType == SkillType.Attack)
                {
                    if (skill.ActualDamage > bestSkill?.ActualDamage)
                    {
                        bestSkill = skill;
                    }
                }
            }

            return bestSkill;
        }

        private GridCell SelectBestPosition(List<GridCell> positions)
        {
            if (positions == null || positions.Count == 0)
            {
                return null;
            }

            GridCell bestPosition = null;
            float bestScore = float.MinValue;

            foreach (var position in positions)
            {
                float score = CalculatePositionScore(position);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = position;
                }
            }

            return bestPosition;
        }

        private float CalculatePositionScore(GridCell position)
        {
            float score = 0f;

            score += position.GetDefenseBonus() * 2f;
            score += position.GetAvoidanceBonus() * 1.5f;

            float closestEnemyDistance = float.MaxValue;
            foreach (var enemy in _playerUnits)
            {
                if (!enemy.IsAlive)
                {
                    continue;
                }
                float distance = position.Position.ManhattanDistance(enemy.GridPosition);
                if (distance < closestEnemyDistance)
                {
                    closestEnemyDistance = distance;
                }
            }

            if (_aiType == AIType.Aggressive)
            {
                score -= closestEnemyDistance * 3f;
            }
            else if (_aiType == AIType.Defensive)
            {
                score += closestEnemyDistance * 1f;
            }
            else
            {
                if (closestEnemyDistance <= _unit.AttackRange)
                {
                    score += 10f;
                }
            }

            if (_selfPreservation > 0.5f)
            {
                int surroundingEnemies = 0;
                foreach (var enemy in _playerUnits)
                {
                    if (!enemy.IsAlive)
                    {
                        continue;
                    }
                    int distance = position.Position.ManhattanDistance(enemy.GridPosition);
                    if (distance <= enemy.AttackRange)
                    {
                        surroundingEnemies++;
                    }
                }
                score -= surroundingEnemies * 5f * _selfPreservation;
            }

            return score;
        }

        private Character.Character FindBestSupportTarget(GridPosition fromPosition)
        {
            if (_allyUnits == null || _allyUnits.Count == 0)
            {
                return null;
            }

            Character.Character bestTarget = null;
            float bestScore = float.MinValue;

            foreach (var ally in _allyUnits)
            {
                if (!ally.IsAlive || ally == _unit)
                {
                    continue;
                }

                float score = CalculateSupportTargetScore(ally, fromPosition);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = ally;
                }
            }

            return bestTarget;
        }

        private float CalculateSupportTargetScore(Character.Character target, GridPosition fromPosition)
        {
            float score = 0f;

            float hpPercentage = (float)target.CurrentHP / target.MaxHP;
            score += (1f - hpPercentage) * 80f;

            int distance = fromPosition.ManhattanDistance(target.GridPosition);
            score -= distance * 2f;

            if (target.HasCondition(ConditionType.Poisoned)) score += 20f;
            if (target.HasCondition(ConditionType.Burned)) score += 15f;
            if (target.HasCondition(ConditionType.Stunned)) score += 30f;

            return score;
        }

        private SkillInstance FindBestSupportSkill(Character.Character target, List<SkillInstance> skills)
        {
            if (skills == null || skills.Count == 0)
            {
                return null;
            }

            SkillInstance bestSkill = null;

            foreach (var skill in skills)
            {
                if (!skill.CanUse(_unit))
                {
                    continue;
                }

                SkillType skillType = skill.SkillData.SkillType;
                
                if (skillType == SkillType.Healing)
                {
                    if (bestSkill == null || skill.ActualHealing > bestSkill.ActualHealing)
                    {
                        bestSkill = skill;
                    }
                }
                else if (skillType == SkillType.Buff)
                {
                    if (bestSkill == null)
                    {
                        bestSkill = skill;
                    }
                }
            }

            return bestSkill;
        }

        public AIControllerSaveData GetSaveData()
        {
            return new AIControllerSaveData
            {
                AIType = (int)_aiType,
                Aggressiveness = _aggressiveness,
                SelfPreservation = _selfPreservation,
                SupportPriority = _supportPriority,
                CurrentRetryCount = _currentRetryCount
            };
        }

        public void LoadSaveData(AIControllerSaveData data)
        {
            if (data == null)
            {
                return;
            }

            _aiType = (AIType)data.AIType;
            _aggressiveness = data.Aggressiveness;
            _selfPreservation = data.SelfPreservation;
            _supportPriority = data.SupportPriority;
            _currentRetryCount = data.CurrentRetryCount;
        }
    }

    [System.Serializable]
    public class AIControllerSaveData
    {
        public int AIType;
        public float Aggressiveness;
        public float SelfPreservation;
        public float SupportPriority;
        public int CurrentRetryCount;
    }
}
