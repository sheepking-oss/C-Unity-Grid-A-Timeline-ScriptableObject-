using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Skills;
using TurnBasedTactics.Movement;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.AI
{
    public class AIManager : MonoBehaviour
    {
        public static AIManager Instance;

        [Header("AI设置")]
        [SerializeField] private float _actionDelay = 0.5f;
        [SerializeField] private float _movementDelay = 0.3f;

        private List<Character.Character> _enemyUnits;
        private List<Character.Character> _playerUnits;
        private bool _isProcessing = false;
        private int _currentUnitIndex = 0;

        public event Action OnAITurnStarted;
        public event Action OnAITurnEnded;
        public event Action<Character.Character> OnUnitActionStarted;
        public event Action<Character.Character> OnUnitActionEnded;

        public bool IsProcessing => _isProcessing;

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

        public void Initialize(List<Character.Character> enemyUnits, List<Character.Character> playerUnits)
        {
            _enemyUnits = new List<Character.Character>(enemyUnits);
            _playerUnits = new List<Character.Character>(playerUnits);

            // 为每个敌人添加AI控制器
            foreach (var enemy in _enemyUnits)
            {
                AIController controller = enemy.GetComponent<AIController>();
                if (controller == null)
                {
                    controller = enemy.gameObject.AddComponent<AIController>();
                }

                // 根据职业设置AI类型
                AIType aiType = AIType.Aggressive;
                if (enemy.CharacterData != null)
                {
                    switch (enemy.CharacterData.CharacterClass)
                    {
                        case CharacterClass.Healer:
                            aiType = AIType.Support;
                            break;
                        case CharacterClass.Mage:
                            aiType = AIType.Aggressive;
                            break;
                        case CharacterClass.Archer:
                            aiType = AIType.Balanced;
                            break;
                        case CharacterClass.Warrior:
                            aiType = AIType.Aggressive;
                            break;
                    }
                }

                controller.Initialize(enemy, aiType);
                controller.SetTargets(_playerUnits, _enemyUnits);
            }
        }

        public void StartAITurn()
        {
            if (_isProcessing)
            {
                return;
            }

            _isProcessing = true;
            _currentUnitIndex = 0;

            OnAITurnStarted?.Invoke();

            StartCoroutine(ProcessAllUnits());
        }

        private System.Collections.IEnumerator ProcessAllUnits()
        {
            // 更新目标列表
            UpdateTargetLists();

            // 按速度排序
            List<Character.Character> sortedUnits = new List<Character.Character>(_enemyUnits);
            sortedUnits.Sort((a, b) => b.Speed.CompareTo(a.Speed));

            foreach (var unit in sortedUnits)
            {
                if (!_isProcessing)
                {
                    yield break;
                }

                if (!unit.IsAlive)
                {
                    continue;
                }

                if (!unit.CanAct() && !unit.CanMove())
                {
                    continue;
                }

                // 等待一下
                yield return new WaitForSeconds(_actionDelay);

                // 处理这个单位
                OnUnitActionStarted?.Invoke(unit);
                yield return ProcessUnit(unit);
                OnUnitActionEnded?.Invoke(unit);

                // 检查战斗是否结束
                if (CheckBattleEnd())
                {
                    _isProcessing = false;
                    OnAITurnEnded?.Invoke();
                    yield break;
                }
            }

            _isProcessing = false;
            OnAITurnEnded?.Invoke();
        }

        private System.Collections.IEnumerator ProcessUnit(Character.Character unit)
        {
            AIController controller = unit.GetComponent<AIController>();
            if (controller == null)
            {
                yield break;
            }

            // 更新目标
            controller.SetTargets(_playerUnits, _enemyUnits);

            // 决定行动
            AIAction action = controller.DecideAction();

            Debug.Log($"{unit.gameObject.name} decided to: {action.ActionType}");

            // 执行行动
            switch (action.ActionType)
            {
                case AIActionType.MoveAndAttack:
                    yield return ExecuteMoveAndAttack(unit, action);
                    break;
                case AIActionType.MoveAndSupport:
                    yield return ExecuteMoveAndSupport(unit, action);
                    break;
                case AIActionType.AttackOnly:
                    yield return ExecuteAttack(unit, action);
                    break;
                case AIActionType.SupportOnly:
                    yield return ExecuteSupport(unit, action);
                    break;
                case AIActionType.MoveOnly:
                    yield return ExecuteMove(unit, action);
                    break;
                case AIActionType.Wait:
                    unit.SetHasMoved(true);
                    unit.SetHasActed(true);
                    break;
            }

            // 减少技能冷却
            SkillManager.Instance.ReduceAllCooldowns(unit);
        }

        private System.Collections.IEnumerator ExecuteMoveAndAttack(Character.Character unit, AIAction action)
        {
            // 先移动
            if (unit.CanMove() && action.TargetPosition != null)
            {
                // 检查是否需要移动
                if (action.TargetPosition.Position != unit.GridPosition)
                {
                    yield return StartCoroutine(MoveUnitTo(unit, action.TargetPosition));
                    yield return new WaitForSeconds(_movementDelay);
                }
            }

            // 然后攻击
            if (unit.CanAct() && action.AttackTarget != null)
            {
                yield return StartCoroutine(AttackTarget(unit, action.AttackTarget, action.SelectedSkill));
            }
        }

        private System.Collections.IEnumerator ExecuteMoveAndSupport(Character.Character unit, AIAction action)
        {
            // 先移动
            if (unit.CanMove() && action.TargetPosition != null)
            {
                if (action.TargetPosition.Position != unit.GridPosition)
                {
                    yield return StartCoroutine(MoveUnitTo(unit, action.TargetPosition));
                    yield return new WaitForSeconds(_movementDelay);
                }
            }

            // 然后使用支持技能
            if (unit.CanAct() && action.AttackTarget != null && action.SelectedSkill != null)
            {
                yield return StartCoroutine(UseSupportSkill(unit, action.AttackTarget, action.SelectedSkill));
            }
        }

        private System.Collections.IEnumerator ExecuteAttack(Character.Character unit, AIAction action)
        {
            if (unit.CanAct() && action.AttackTarget != null)
            {
                yield return StartCoroutine(AttackTarget(unit, action.AttackTarget, action.SelectedSkill));
            }
        }

        private System.Collections.IEnumerator ExecuteSupport(Character.Character unit, AIAction action)
        {
            if (unit.CanAct() && action.AttackTarget != null && action.SelectedSkill != null)
            {
                yield return StartCoroutine(UseSupportSkill(unit, action.AttackTarget, action.SelectedSkill));
            }
        }

        private System.Collections.IEnumerator ExecuteMove(Character.Character unit, AIAction action)
        {
            if (unit.CanMove() && action.TargetPosition != null)
            {
                if (action.TargetPosition.Position != unit.GridPosition)
                {
                    yield return StartCoroutine(MoveUnitTo(unit, action.TargetPosition));
                }
            }
        }

        private System.Collections.IEnumerator MoveUnitTo(Character.Character unit, GridCell targetCell)
        {
            // 从原位置移除
            GridCell originalCell = GridManager.Instance.GetCell(unit.GridPosition);
            if (originalCell != null)
            {
                originalCell.SetUnit(null);
            }

            // 计算路径
            List<GridCell> path = Pathfinding.Instance.FindPath(
                unit.GridPosition,
                targetCell.Position,
                unit
            );

            if (path == null || path.Count == 0)
            {
                Debug.LogWarning($"No path found for {unit.gameObject.name}");
                // 恢复原位置
                if (originalCell != null)
                {
                    originalCell.SetUnit(unit);
                }
                yield break;
            }

            // 沿路径移动
            foreach (var cell in path)
            {
                Vector3 targetWorldPos = GridManager.Instance.GetWorldPosition(cell.Position);
                Vector3 currentPos = unit.transform.position;

                while (Vector3.Distance(currentPos, targetWorldPos) > 0.01f)
                {
                    unit.transform.position = Vector3.MoveTowards(
                        currentPos,
                        targetWorldPos,
                        5f * Time.deltaTime
                    );

                    // 面向移动方向
                    Vector3 direction = (targetWorldPos - currentPos).normalized;
                    if (direction != Vector3.zero)
                    {
                        unit.transform.rotation = Quaternion.Slerp(
                            unit.transform.rotation,
                            Quaternion.LookRotation(direction),
                            10f * Time.deltaTime
                        );
                    }

                    currentPos = unit.transform.position;
                    yield return null;
                }

                unit.transform.position = targetWorldPos;
            }

            // 更新网格位置
            unit.SetPosition(targetCell.Position);
            targetCell.SetUnit(unit);

            // 标记已移动
            unit.SetHasMoved(true);

            Debug.Log($"{unit.gameObject.name} moved to {targetCell.Position}");
        }

        private System.Collections.IEnumerator AttackTarget(Character.Character unit, GridCell targetCell, SkillInstance skill)
        {
            if (skill == null)
            {
                skill = unit.BasicAttack;
            }

            if (skill == null || !skill.CanUse(unit))
            {
                yield break;
            }

            Character.Character target = targetCell.Unit;
            if (target == null || !target.IsAlive)
            {
                yield break;
            }

            // 面向目标
            Vector3 targetDirection = (target.transform.position - unit.transform.position).normalized;
            if (targetDirection != Vector3.zero)
            {
                unit.transform.rotation = Quaternion.LookRotation(targetDirection);
            }

            yield return new WaitForSeconds(0.2f);

            // 使用技能
            List<GridCell> targets = new List<GridCell> { targetCell };
            skill.Use(unit, targets);

            // 标记已行动
            unit.SetHasActed(true);

            Debug.Log($"{unit.gameObject.name} attacked {target.gameObject.name}");

            yield return new WaitForSeconds(0.3f);
        }

        private System.Collections.IEnumerator UseSupportSkill(Character.Character unit, GridCell targetCell, SkillInstance skill)
        {
            if (skill == null || !skill.CanUse(unit))
            {
                yield break;
            }

            Character.Character target = targetCell.Unit;
            if (target == null || !target.IsAlive)
            {
                yield break;
            }

            yield return new WaitForSeconds(0.2f);

            // 使用技能
            List<GridCell> targets = new List<GridCell> { targetCell };
            skill.Use(unit, targets);

            // 标记已行动
            unit.SetHasActed(true);

            Debug.Log($"{unit.gameObject.name} used {skill.SkillData.DisplayName} on {target.gameObject.name}");

            yield return new WaitForSeconds(0.3f);
        }

        private void UpdateTargetLists()
        {
            // 过滤掉死亡的单位
            List<Character.Character> aliveEnemies = new List<Character.Character>();
            foreach (var enemy in _enemyUnits)
            {
                if (enemy.IsAlive)
                {
                    aliveEnemies.Add(enemy);
                }
            }
            _enemyUnits = aliveEnemies;

            List<Character.Character> alivePlayers = new List<Character.Character>();
            foreach (var player in _playerUnits)
            {
                if (player.IsAlive)
                {
                    alivePlayers.Add(player);
                }
            }
            _playerUnits = alivePlayers;
        }

        private bool CheckBattleEnd()
        {
            bool playerAllDead = true;
            bool enemyAllDead = true;

            foreach (var player in _playerUnits)
            {
                if (player.IsAlive)
                {
                    playerAllDead = false;
                    break;
                }
            }

            foreach (var enemy in _enemyUnits)
            {
                if (enemy.IsAlive)
                {
                    enemyAllDead = false;
                    break;
                }
            }

            return playerAllDead || enemyAllDead;
        }

        public void CancelAITurn()
        {
            StopAllCoroutines();
            _isProcessing = false;
        }

        public void AddEnemyUnit(Character.Character unit)
        {
            if (!_enemyUnits.Contains(unit))
            {
                _enemyUnits.Add(unit);
            }
        }

        public void RemoveEnemyUnit(Character.Character unit)
        {
            _enemyUnits.Remove(unit);
        }

        public void AddPlayerUnit(Character.Character unit)
        {
            if (!_playerUnits.Contains(unit))
            {
                _playerUnits.Add(unit);
            }
        }

        public void RemovePlayerUnit(Character.Character unit)
        {
            _playerUnits.Remove(unit);
        }
    }
}
