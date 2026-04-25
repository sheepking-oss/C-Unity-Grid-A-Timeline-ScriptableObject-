using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Skills;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace TurnBasedTactics.AI
{
    public class AIManager : MonoBehaviour
    {
        public static AIManager Instance;

        [Header("AI行为配置")]
        [SerializeField] private float _actionDelay = 0.5f;
        [SerializeField] private float _moveStepDelay = 0.1f;
        [SerializeField] private int _maxPathRecalculations = 2;
        [SerializeField] private bool _logAIActions = true;

        private List<Character.Character> _playerUnits;
        private List<Character.Character> _enemyUnits;
        private int _currentEnemyIndex;
        private bool _isProcessingTurn;
        private int _currentPathRecalculations;

        public bool IsProcessingTurn => _isProcessingTurn;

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

        public void InitializeAI(List<Character.Character> playerUnits, List<Character.Character> enemyUnits)
        {
            _playerUnits = playerUnits;
            _enemyUnits = enemyUnits;

            foreach (var enemy in enemyUnits)
            {
                if (enemy != null && enemy.IsAlive)
                {
                    AIController controller = enemy.GetComponent<AIController>();
                    if (controller != null)
                    {
                        AIType aiType = DetermineAIType(enemy);
                        controller.Initialize(enemy, aiType);
                        controller.SetTargets(playerUnits, enemyUnits);
                    }
                }
            }
        }

        private AIType DetermineAIType(Character.Character unit)
        {
            if (unit.CharacterData == null)
            {
                return AIType.Aggressive;
            }

            switch (unit.CharacterData.CharacterClass)
            {
                case CharacterClass.Healer:
                    return AIType.Support;
                case CharacterClass.Mage:
                    return AIType.Aggressive;
                case CharacterClass.Archer:
                    return AIType.Aggressive;
                case CharacterClass.Warrior:
                    return AIType.Balanced;
                default:
                    return AIType.Aggressive;
            }
        }

        public void StartEnemyTurn()
        {
            if (_enemyUnits == null || _enemyUnits.Count == 0)
            {
                TurnSystem.TurnManager.Instance.EndEnemyTurn();
                return;
            }

            _currentEnemyIndex = 0;
            _isProcessingTurn = true;
            
            UpdateTargets();
            StartCoroutine(ProcessEnemyTurn());
        }

        private void UpdateTargets()
        {
            foreach (var enemy in _enemyUnits)
            {
                if (enemy != null && enemy.IsAlive)
                {
                    AIController controller = enemy.GetComponent<AIController>();
                    if (controller != null)
                    {
                        controller.SetTargets(_playerUnits, _enemyUnits);
                    }
                }
            }
        }

        private IEnumerator ProcessEnemyTurn()
        {
            yield return new WaitForSeconds(_actionDelay);

            while (_currentEnemyIndex < _enemyUnits.Count)
            {
                Character.Character currentEnemy = _enemyUnits[_currentEnemyIndex];

                if (currentEnemy == null || !currentEnemy.IsAlive)
                {
                    _currentEnemyIndex++;
                    continue;
                }

                if (_logAIActions)
                {
                    Debug.Log($"[AI] Processing turn for: {currentEnemy.gameObject.name}");
                }

                UpdateTargets();

                AIController controller = currentEnemy.GetComponent<AIController>();
                if (controller != null)
                {
                    _currentPathRecalculations = 0;
                    AIAction action = controller.DecideAction();

                    if (action == null)
                    {
                        if (_logAIActions)
                        {
                            Debug.LogWarning($"[AI] {currentEnemy.gameObject.name} received null action, waiting");
                        }
                        yield return WaitAndNextEnemy();
                        continue;
                    }

                    if (_logAIActions)
                    {
                        Debug.Log($"[AI] {currentEnemy.gameObject.name} decided action: {action.ActionType}");
                    }

                    bool actionSuccess = false;
                    
                    while (_currentPathRecalculations < _maxPathRecalculations)
                    {
                        actionSuccess = yield return ExecuteAction(currentEnemy, action);
                        
                        if (actionSuccess)
                        {
                            break;
                        }

                        _currentPathRecalculations++;
                        
                        if (_currentPathRecalculations < _maxPathRecalculations)
                        {
                            if (_logAIActions)
                            {
                                Debug.LogWarning($"[AI] Action failed, recalculating (attempt {_currentPathRecalculations + 1}/{_maxPathRecalculations})");
                            }
                            
                            yield return new WaitForSeconds(_actionDelay * 0.5f);
                            action = controller.DecideAction();
                        }
                    }

                    if (!actionSuccess)
                    {
                        if (_logAIActions)
                        {
                            Debug.LogWarning($"[AI] {currentEnemy.gameObject.name} failed all action attempts, waiting");
                        }
                    }
                }

                yield return WaitAndNextEnemy();
            }

            _isProcessingTurn = false;
            TurnSystem.TurnManager.Instance.EndEnemyTurn();
        }

        private IEnumerator<bool> ExecuteAction(Character.Character enemy, AIAction action)
        {
            if (action == null)
            {
                yield return false;
            }

            switch (action.ActionType)
            {
                case AIActionType.MoveAndAttack:
                    yield return StartCoroutine(MoveAndAttack(enemy, action));
                    break;
                case AIActionType.MoveOnly:
                    yield return StartCoroutine(MoveOnly(enemy, action));
                    break;
                case AIActionType.AttackOnly:
                    yield return StartCoroutine(AttackOnly(enemy, action));
                    break;
                case AIActionType.MoveAndSupport:
                    yield return StartCoroutine(MoveAndSupport(enemy, action));
                    break;
                case AIActionType.SupportOnly:
                    yield return StartCoroutine(SupportOnly(enemy, action));
                    break;
                case AIActionType.Wait:
                    enemy.EndTurn();
                    yield return true;
                    break;
                default:
                    enemy.EndTurn();
                    yield return false;
                    break;
            }
        }

        private IEnumerator<bool> MoveAndAttack(Character.Character enemy, AIAction action)
        {
            if (action.TargetPosition == null)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] MoveAndAttack: TargetPosition is null");
                }
                yield return false;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {enemy.gameObject.name} moving to ({action.TargetPosition.Position.X}, {action.TargetPosition.Position.Y})");
            }

            bool moveSuccess = yield return StartCoroutine(MoveUnitTo(enemy, action.TargetPosition));

            if (!moveSuccess)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] {enemy.gameObject.name} failed to move, trying alternative...");
                }

                GridCell alternative = FindAlternativePosition(enemy, action.TargetPosition);
                if (alternative != null)
                {
                    moveSuccess = yield return StartCoroutine(MoveUnitTo(enemy, alternative));
                }
            }

            if (moveSuccess)
            {
                yield return new WaitForSeconds(_actionDelay);

                if (action.AttackTarget != null && enemy.CanAct())
                {
                    if (_logAIActions)
                    {
                        Debug.Log($"[AI] {enemy.gameObject.name} attacking target at ({action.AttackTarget.Position.X}, {action.AttackTarget.Position.Y})");
                    }

                    Character.Character target = action.AttackTarget.Unit;
                    if (target != null)
                    {
                        yield return StartCoroutine(PerformAttack(enemy, target, action.SelectedSkill));
                    }
                }
            }

            enemy.EndTurn();
            yield return moveSuccess;
        }

        private IEnumerator<bool> MoveOnly(Character.Character enemy, AIAction action)
        {
            if (action.TargetPosition == null)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] MoveOnly: TargetPosition is null");
                }
                yield return false;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {enemy.gameObject.name} moving only to ({action.TargetPosition.Position.X}, {action.TargetPosition.Position.Y})");
            }

            bool moveSuccess = yield return StartCoroutine(MoveUnitTo(enemy, action.TargetPosition));

            if (!moveSuccess)
            {
                GridCell alternative = FindAlternativePosition(enemy, action.TargetPosition);
                if (alternative != null)
                {
                    moveSuccess = yield return StartCoroutine(MoveUnitTo(enemy, alternative));
                }
            }

            enemy.EndTurn();
            yield return moveSuccess;
        }

        private IEnumerator<bool> AttackOnly(Character.Character enemy, AIAction action)
        {
            if (action.AttackTarget == null)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] AttackOnly: AttackTarget is null");
                }
                yield return false;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {enemy.gameObject.name} attacking only at ({action.AttackTarget.Position.X}, {action.AttackTarget.Position.Y})");
            }

            Character.Character target = action.AttackTarget.Unit;
            if (target != null && enemy.CanAct())
            {
                yield return StartCoroutine(PerformAttack(enemy, target, action.SelectedSkill));
            }

            enemy.EndTurn();
            yield return true;
        }

        private IEnumerator<bool> MoveAndSupport(Character.Character enemy, AIAction action)
        {
            if (action.TargetPosition == null)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] MoveAndSupport: TargetPosition is null");
                }
                yield return false;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {enemy.gameObject.name} moving to support from ({action.TargetPosition.Position.X}, {action.TargetPosition.Position.Y})");
            }

            bool moveSuccess = yield return StartCoroutine(MoveUnitTo(enemy, action.TargetPosition));

            if (moveSuccess)
            {
                yield return new WaitForSeconds(_actionDelay);

                if (action.AttackTarget != null && enemy.CanAct())
                {
                    Character.Character target = action.AttackTarget.Unit;
                    if (target != null)
                    {
                        yield return StartCoroutine(PerformSupport(enemy, target, action.SelectedSkill));
                    }
                }
            }

            enemy.EndTurn();
            yield return moveSuccess;
        }

        private IEnumerator<bool> SupportOnly(Character.Character enemy, AIAction action)
        {
            if (action.AttackTarget == null)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] SupportOnly: AttackTarget is null");
                }
                yield return false;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {enemy.gameObject.name} supporting only at ({action.AttackTarget.Position.X}, {action.AttackTarget.Position.Y})");
            }

            Character.Character target = action.AttackTarget.Unit;
            if (target != null && enemy.CanAct())
            {
                yield return StartCoroutine(PerformSupport(enemy, target, action.SelectedSkill));
            }

            enemy.EndTurn();
            yield return true;
        }

        private IEnumerator<bool> MoveUnitTo(Character.Character unit, GridCell targetCell)
        {
            if (unit == null || targetCell == null)
            {
                yield return false;
            }

            GridCell originalCell = GridManager.Instance.GetCell(unit.GridPosition);
            if (originalCell == null)
            {
                yield return false;
            }

            if (targetCell.Position == unit.GridPosition)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] {unit.gameObject.name} already at target position");
                }
                yield return true;
            }

            if (!targetCell.CanBeStoppedOn(unit))
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] {unit.gameObject.name} cannot stop on target position");
                }
                yield return false;
            }

            List<GridCell> path = null;

            if (AdvancedPathfinding.Instance != null)
            {
                PathfindingResult pathResult = AdvancedPathfinding.Instance.FindPathAdvanced(
                    unit.GridPosition,
                    targetCell.Position,
                    unit,
                    true,
                    false);

                if (pathResult.Status == PathfindingStatus.Success || 
                    pathResult.Status == PathfindingStatus.SuccessWithAlternative)
                {
                    path = pathResult.MainPath;
                }
            }

            if (path == null || path.Count == 0)
            {
                path = Pathfinding.Instance.FindPath(unit.GridPosition, targetCell.Position, unit);
            }

            if (path == null || path.Count == 0)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] No path found for {unit.gameObject.name} to ({targetCell.Position.X}, {targetCell.Position.Y})");
                }
                yield return false;
            }

            int maxMoveCost = unit.MoveRange;
            int currentMoveCost = 0;
            List<GridCell> validPath = new List<GridCell>();

            foreach (var cell in path)
            {
                if (currentMoveCost + cell.MoveCost <= maxMoveCost)
                {
                    validPath.Add(cell);
                    currentMoveCost += cell.MoveCost;
                }
                else
                {
                    break;
                }
            }

            if (validPath.Count == 0)
            {
                if (_logAIActions)
                {
                    Debug.LogWarning($"[AI] {unit.gameObject.name} path too long, cannot reach target");
                }
                yield return false;
            }

            GridCell actualTarget = validPath[validPath.Count - 1];
            
            if (actualTarget.Position != targetCell.Position && !actualTarget.CanBeStoppedOn(unit))
            {
                for (int i = validPath.Count - 1; i >= 0; i--)
                {
                    if (validPath[i].CanBeStoppedOn(unit))
                    {
                        actualTarget = validPath[i];
                        validPath.RemoveRange(i + 1, validPath.Count - i - 1);
                        break;
                    }
                }
            }

            originalCell.SetUnit(null);

            foreach (var cell in validPath)
            {
                unit.SetPosition(cell.Position);
                unit.transform.position = GridManager.Instance.GridToWorld(cell.Position);
                unit.OnMove?.Invoke();
                
                yield return new WaitForSeconds(_moveStepDelay);
            }

            actualTarget.SetUnit(unit);
            unit.UseMove();

            if (_logAIActions)
            {
                Debug.Log($"[AI] {unit.gameObject.name} successfully moved to ({actualTarget.Position.X}, {actualTarget.Position.Y})");
            }

            yield return true;
        }

        private GridCell FindAlternativePosition(Character.Character unit, GridCell preferredTarget)
        {
            if (preferredTarget == null)
            {
                return null;
            }

            List<GridCell> candidates = new List<GridCell>();

            int range = 3;
            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    if (x == 0 && y == 0)
                    {
                        continue;
                    }

                    GridPosition pos = new GridPosition(
                        preferredTarget.Position.X + x,
                        preferredTarget.Position.Y + y);

                    if (GridManager.Instance.IsValidPosition(pos))
                    {
                        GridCell cell = GridManager.Instance.GetCell(pos);
                        if (cell != null && cell.CanBeStoppedOn(unit))
                        {
                            candidates.Add(cell);
                        }
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            candidates.Sort((a, b) =>
            {
                int distA = a.Position.ManhattanDistance(preferredTarget.Position);
                int distB = b.Position.ManhattanDistance(preferredTarget.Position);
                return distA.CompareTo(distB);
            });

            List<Character.Character> targets = _playerUnits;
            if (targets != null && targets.Count > 0)
            {
                foreach (var candidate in candidates)
                {
                    foreach (var target in targets)
                    {
                        if (target.IsAlive)
                        {
                            int distance = candidate.Position.ManhattanDistance(target.GridPosition);
                            if (distance <= unit.AttackRange)
                            {
                                return candidate;
                            }
                        }
                    }
                }
            }

            return candidates[0];
        }

        private IEnumerator PerformAttack(Character.Character attacker, Character.Character target, SkillInstance skill)
        {
            if (skill == null)
            {
                skill = attacker.BasicAttack;
            }

            if (skill == null)
            {
                yield break;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {attacker.gameObject.name} using {skill.SkillData.DisplayName} on {target.gameObject.name}");
            }

            yield return new WaitForSeconds(_actionDelay);

            skill.Use(attacker, target);
            attacker.UseAction();

            yield return new WaitForSeconds(_actionDelay);
        }

        private IEnumerator PerformSupport(Character.Character caster, Character.Character target, SkillInstance skill)
        {
            if (skill == null)
            {
                yield break;
            }

            if (_logAIActions)
            {
                Debug.Log($"[AI] {caster.gameObject.name} using support skill {skill.SkillData.DisplayName} on {target.gameObject.name}");
            }

            yield return new WaitForSeconds(_actionDelay);

            skill.Use(caster, target);
            caster.UseAction();

            yield return new WaitForSeconds(_actionDelay);
        }

        private IEnumerator WaitAndNextEnemy()
        {
            yield return new WaitForSeconds(_actionDelay);
            _currentEnemyIndex++;
        }

        public void ForceEndProcessing()
        {
            _isProcessingTurn = false;
            StopAllCoroutines();
        }

        public AIManagerSaveData GetSaveData()
        {
            AIManagerSaveData data = new AIManagerSaveData
            {
                IsProcessingTurn = _isProcessingTurn,
                CurrentEnemyIndex = _currentEnemyIndex,
                CurrentPathRecalculations = _currentPathRecalculations
            };

            List<int> playerUnitIds = new List<int>();
            List<int> enemyUnitIds = new List<int>();

            if (_playerUnits != null)
            {
                foreach (var unit in _playerUnits)
                {
                    if (unit != null)
                    {
                        playerUnitIds.Add(unit.GetInstanceID());
                    }
                }
            }

            if (_enemyUnits != null)
            {
                foreach (var unit in _enemyUnits)
                {
                    if (unit != null)
                    {
                        enemyUnitIds.Add(unit.GetInstanceID());
                    }
                }
            }

            data.PlayerUnitInstanceIds = playerUnitIds.ToArray();
            data.EnemyUnitInstanceIds = enemyUnitIds.ToArray();

            List<AIControllerSaveData> controllerData = new List<AIControllerSaveData>();
            if (_enemyUnits != null)
            {
                foreach (var enemy in _enemyUnits)
                {
                    if (enemy != null)
                    {
                        AIController controller = enemy.GetComponent<AIController>();
                        if (controller != null)
                        {
                            controllerData.Add(controller.GetSaveData());
                        }
                    }
                }
            }

            data.ControllerSaveData = controllerData.ToArray();

            return data;
        }

        public void LoadSaveData(AIManagerSaveData data, Dictionary<int, Character.Character> unitLookup)
        {
            if (data == null)
            {
                return;
            }

            _isProcessingTurn = data.IsProcessingTurn;
            _currentEnemyIndex = data.CurrentEnemyIndex;
            _currentPathRecalculations = data.CurrentPathRecalculations;

            _playerUnits = new List<Character.Character>();
            _enemyUnits = new List<Character.Character>();

            if (unitLookup != null)
            {
                if (data.PlayerUnitInstanceIds != null)
                {
                    foreach (var id in data.PlayerUnitInstanceIds)
                    {
                        if (unitLookup.TryGetValue(id, out var unit))
                        {
                            _playerUnits.Add(unit);
                        }
                    }
                }

                if (data.EnemyUnitInstanceIds != null)
                {
                    foreach (var id in data.EnemyUnitInstanceIds)
                    {
                        if (unitLookup.TryGetValue(id, out var unit))
                        {
                            _enemyUnits.Add(unit);
                        }
                    }
                }
            }

            if (data.ControllerSaveData != null && _enemyUnits != null)
            {
                int controllerIndex = 0;
                foreach (var enemy in _enemyUnits)
                {
                    if (enemy != null && controllerIndex < data.ControllerSaveData.Length)
                    {
                        AIController controller = enemy.GetComponent<AIController>();
                        if (controller != null)
                        {
                            controller.LoadSaveData(data.ControllerSaveData[controllerIndex]);
                        }
                        controllerIndex++;
                    }
                }
            }
        }
    }

    [System.Serializable]
    public class AIManagerSaveData
    {
        public bool IsProcessingTurn;
        public int CurrentEnemyIndex;
        public int CurrentPathRecalculations;
        public int[] PlayerUnitInstanceIds;
        public int[] EnemyUnitInstanceIds;
        public AIControllerSaveData[] ControllerSaveData;
    }
}
