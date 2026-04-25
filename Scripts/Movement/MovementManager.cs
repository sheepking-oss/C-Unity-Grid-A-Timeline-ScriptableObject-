using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Movement
{
    public class MovementManager : MonoBehaviour
    {
        public static MovementManager Instance;

        [Header("移动设置")]
        [SerializeField] private float _moveSpeed = 5f;
        [SerializeField] private float _rotationSpeed = 10f;
        [SerializeField] private bool _showPathPreview = true;

        [Header("可视化")]
        [SerializeField] private Color _movementRangeColor = new Color(0f, 0.5f, 1f, 0.3f);
        [SerializeField] private Color _pathPreviewColor = new Color(1f, 0.8f, 0f, 0.5f);
        [SerializeField] private Color _targetPositionColor = new Color(0f, 1f, 0f, 0.5f);

        private Character.Character _selectedUnit;
        private List<GridCell> _movementRange = new List<GridCell>();
        private List<GridCell> _previewPath = new List<GridCell>();
        private GridCell _targetPosition;
        private bool _isMoving = false;
        private bool _isSelectingMovement = false;

        public event Action<Character.Character> OnMovementSelected;
        public event Action OnMovementDeselected;
        public event Action<List<GridCell>> OnMovementRangeShown;
        public event Action<List<GridCell>> OnPathPreviewUpdated;
        public event Action<Character.Character, GridCell, GridCell> OnUnitMoved;
        public event Action<Character.Character> OnMovementCompleted;

        public Character.Character SelectedUnit => _selectedUnit;
        public List<GridCell> MovementRange => _movementRange;
        public List<GridCell> PreviewPath => _previewPath;
        public GridCell TargetPosition => _targetPosition;
        public bool IsMoving => _isMoving;
        public bool IsSelectingMovement => _isSelectingMovement;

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

        public void SelectUnitForMovement(Character.Character unit)
        {
            if (unit == null)
            {
                return;
            }

            if (!unit.CanMove())
            {
                Debug.Log($"{unit.gameObject.name} cannot move!");
                return;
            }

            _selectedUnit = unit;
            _isSelectingMovement = true;

            // 计算移动范围
            CalculateMovementRange();

            OnMovementSelected?.Invoke(unit);
            OnMovementRangeShown?.Invoke(_movementRange);

            // 高亮显示移动范围
            if (_showPathPreview)
            {
                HighlightMovementRange();
            }

            Debug.Log($"Selected {unit.gameObject.name} for movement");
        }

        public void DeselectMovement()
        {
            _selectedUnit = null;
            _isSelectingMovement = false;
            _movementRange.Clear();
            _previewPath.Clear();
            _targetPosition = null;

            // 清除高亮
            ClearHighlights();

            OnMovementDeselected?.Invoke();

            Debug.Log("Deselected movement");
        }

        private void CalculateMovementRange()
        {
            if (_selectedUnit == null)
            {
                return;
            }

            _movementRange = Pathfinding.Instance.GetReachableCells(
                _selectedUnit.GridPosition,
                _selectedUnit.MoveRange,
                _selectedUnit
            );

            // 过滤掉被敌方单位占据的位置
            List<GridCell> validRange = new List<GridCell>();
            foreach (var cell in _movementRange)
            {
                // 可以通过友方单位，但不能停在友方单位位置
                if (!cell.IsOccupied || 
                    (cell.Unit != null && cell.Unit == _selectedUnit))
                {
                    validRange.Add(cell);
                }
            }

            _movementRange = validRange;
        }

        public bool IsValidMovementTarget(GridCell cell)
        {
            if (!_isSelectingMovement || _selectedUnit == null)
            {
                return false;
            }

            if (!_movementRange.Contains(cell))
            {
                return false;
            }

            // 检查目标位置是否被敌方单位占据
            if (cell.IsOccupied && cell.Unit != null)
            {
                if (cell.Unit.Team != _selectedUnit.Team)
                {
                    return false;
                }
                // 友方单位可以通过但不能停驻
                return false;
            }

            return true;
        }

        public void UpdatePathPreview(GridCell targetCell)
        {
            if (!_isSelectingMovement || _selectedUnit == null)
            {
                return;
            }

            if (!IsValidMovementTarget(targetCell))
            {
                _previewPath.Clear();
                OnPathPreviewUpdated?.Invoke(_previewPath);
                return;
            }

            // 计算路径
            _previewPath = Pathfinding.Instance.FindPath(
                _selectedUnit.GridPosition,
                targetCell.Position,
                _selectedUnit
            );

            // 检查路径是否在移动范围内
            if (_previewPath != null && _previewPath.Count > 0)
            {
                int pathCost = Pathfinding.Instance.CalculatePathCost(_previewPath);
                if (pathCost > _selectedUnit.MoveRange)
                {
                    _previewPath = null;
                }
            }

            _targetPosition = targetCell;

            OnPathPreviewUpdated?.Invoke(_previewPath);

            // 高亮显示路径
            if (_showPathPreview && _previewPath != null)
            {
                HighlightPath();
            }
        }

        public bool MoveUnit(GridCell targetCell)
        {
            if (!_isSelectingMovement || _selectedUnit == null)
            {
                return false;
            }

            if (!IsValidMovementTarget(targetCell))
            {
                Debug.Log("Invalid movement target!");
                return false;
            }

            // 获取路径
            List<GridCell> path = Pathfinding.Instance.FindPath(
                _selectedUnit.GridPosition,
                targetCell.Position,
                _selectedUnit
            );

            if (path == null || path.Count == 0)
            {
                Debug.Log("No valid path found!");
                return false;
            }

            // 检查路径是否在移动范围内
            int pathCost = Pathfinding.Instance.CalculatePathCost(path);
            if (pathCost > _selectedUnit.MoveRange)
            {
                Debug.Log("Path too long!");
                return false;
            }

            // 开始移动
            StartCoroutine(MoveAlongPath(path, targetCell));

            return true;
        }

        private System.Collections.IEnumerator MoveAlongPath(List<GridCell> path, GridCell targetCell)
        {
            _isMoving = true;

            GridCell originalPosition = GridManager.Instance.GetCell(_selectedUnit.GridPosition);

            // 从原位置移除单位
            if (originalPosition != null)
            {
                originalPosition.SetUnit(null);
            }

            // 沿路径移动
            foreach (var cell in path)
            {
                Vector3 targetWorldPos = GridManager.Instance.GetWorldPosition(cell.Position);
                Vector3 currentPos = _selectedUnit.transform.position;

                // 移动到目标位置
                while (Vector3.Distance(currentPos, targetWorldPos) > 0.01f)
                {
                    _selectedUnit.transform.position = Vector3.MoveTowards(
                        currentPos,
                        targetWorldPos,
                        _moveSpeed * Time.deltaTime
                    );

                    // 面向移动方向
                    Vector3 direction = (targetWorldPos - currentPos).normalized;
                    if (direction != Vector3.zero)
                    {
                        _selectedUnit.transform.rotation = Quaternion.Slerp(
                            _selectedUnit.transform.rotation,
                            Quaternion.LookRotation(direction),
                            _rotationSpeed * Time.deltaTime
                        );
                    }

                    currentPos = _selectedUnit.transform.position;
                    yield return null;
                }

                _selectedUnit.transform.position = targetWorldPos;
            }

            // 更新网格位置
            _selectedUnit.SetPosition(targetCell.Position);

            // 在目标位置放置单位
            targetCell.SetUnit(_selectedUnit);

            // 标记已移动
            _selectedUnit.SetHasMoved(true);

            _isMoving = false;

            OnUnitMoved?.Invoke(_selectedUnit, originalPosition, targetCell);
            OnMovementCompleted?.Invoke(_selectedUnit);

            // 取消选择移动
            DeselectMovement();

            Debug.Log($"{_selectedUnit.gameObject.name} moved to {targetCell.Position}");
        }

        public void CancelMovement()
        {
            if (_isMoving)
            {
                StopAllCoroutines();
                _isMoving = false;
            }

            DeselectMovement();
        }

        private void HighlightMovementRange()
        {
            GridManager.Instance.HighlightCells(_movementRange, _movementRangeColor);
        }

        private void HighlightPath()
        {
            // 先清除之前的高亮
            GridManager.Instance.ClearHighlights();

            // 高亮移动范围
            GridManager.Instance.HighlightCells(_movementRange, _movementRangeColor);

            // 高亮路径
            if (_previewPath != null && _previewPath.Count > 0)
            {
                GridManager.Instance.HighlightCells(_previewPath, _pathPreviewColor);
            }

            // 高亮目标位置
            if (_targetPosition != null)
            {
                GridManager.Instance.HighlightCells(new List<GridCell> { _targetPosition }, _targetPositionColor);
            }
        }

        private void ClearHighlights()
        {
            GridManager.Instance.ClearHighlights();
        }

        public int GetPathCost(GridCell start, GridCell end)
        {
            List<GridCell> path = Pathfinding.Instance.FindPath(start.Position, end.Position);
            return Pathfinding.Instance.CalculatePathCost(path);
        }

        public bool CanReachPosition(GridPosition start, GridPosition end, int maxRange, Character.Character mover = null)
        {
            List<GridCell> reachable = Pathfinding.Instance.GetReachableCells(start, maxRange, mover);
            GridCell endCell = GridManager.Instance.GetCell(end);
            return reachable.Contains(endCell);
        }

        public void ShowAttackRange(Character.Character attacker)
        {
            if (attacker == null)
            {
                return;
            }

            List<GridCell> attackRange = Pathfinding.Instance.GetAttackableCells(
                attacker.GridPosition,
                attacker.AttackRange,
                false
            );

            // 过滤出有敌方单位的位置
            List<GridCell> validTargets = new List<GridCell>();
            foreach (var cell in attackRange)
            {
                if (cell.IsOccupied && cell.Unit != null && cell.Unit.Team != attacker.Team)
                {
                    validTargets.Add(cell);
                }
            }

            // 高亮攻击范围
            Color attackRangeColor = new Color(1f, 0f, 0f, 0.3f);
            GridManager.Instance.HighlightCells(attackRange, attackRangeColor);

            // 高亮有效目标
            Color targetColor = new Color(1f, 0.5f, 0f, 0.5f);
            GridManager.Instance.HighlightCells(validTargets, targetColor);
        }
    }
}
