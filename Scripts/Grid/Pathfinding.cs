using UnityEngine;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Combat;
using System.Collections.Generic;
using System.Linq;

namespace TurnBasedTactics.Grid
{
    public class Pathfinding : MonoBehaviour
    {
        public static Pathfinding Instance;

        private GridManager _gridManager;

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

            _gridManager = GetComponent<GridManager>();
            if (_gridManager == null)
            {
                _gridManager = GridManager.Instance;
            }
        }

        public List<GridCell> FindPath(GridPosition startPos, GridPosition endPos, Character.Character mover = null)
        {
            GridCell startCell = _gridManager.GetCell(startPos);
            GridCell endCell = _gridManager.GetCell(endPos);

            if (startCell == null || endCell == null)
            {
                return null;
            }

            List<GridCell> openSet = new List<GridCell>();
            HashSet<GridCell> closedSet = new HashSet<GridCell>();

            for (int x = 0; x < _gridManager.Width; x++)
            {
                for (int y = 0; y < _gridManager.Height; y++)
                {
                    _gridManager.Grid[x, y].ResetPathfinding();
                }
            }

            openSet.Add(startCell);

            while (openSet.Count > 0)
            {
                GridCell currentCell = openSet[0];
                for (int i = 1; i < openSet.Count; i++)
                {
                    if (openSet[i].FCost < currentCell.FCost || 
                        (openSet[i].FCost == currentCell.FCost && openSet[i].HCost < currentCell.HCost))
                    {
                        currentCell = openSet[i];
                    }
                }

                openSet.Remove(currentCell);
                closedSet.Add(currentCell);

                if (currentCell == endCell)
                {
                    return RetracePath(startCell, endCell);
                }

                foreach (GridCell neighbor in _gridManager.GetNeighbors(currentCell))
                {
                    if (!neighbor.IsWalkable || closedSet.Contains(neighbor))
                    {
                        if (neighbor != endCell)
                        {
                            continue;
                        }
                    }

                    if (mover != null && neighbor.IsOccupied && neighbor != endCell)
                    {
                        if (neighbor.Unit.Team != mover.Team)
                        {
                            continue;
                        }
                    }

                    int newMovementCostToNeighbor = currentCell.GCost + GetDistance(currentCell, neighbor) + neighbor.MoveCost;
                    
                    if (newMovementCostToNeighbor < neighbor.GCost || !openSet.Contains(neighbor))
                    {
                        neighbor.GCost = newMovementCostToNeighbor;
                        neighbor.HCost = GetDistance(neighbor, endCell);
                        neighbor.Parent = currentCell;

                        if (!openSet.Contains(neighbor))
                        {
                            openSet.Add(neighbor);
                        }
                    }
                }
            }

            return null;
        }

        private List<GridCell> RetracePath(GridCell startCell, GridCell endCell)
        {
            List<GridCell> path = new List<GridCell>();
            GridCell currentCell = endCell;

            while (currentCell != startCell)
            {
                path.Add(currentCell);
                currentCell = currentCell.Parent;
            }

            path.Reverse();
            return path;
        }

        private int GetDistance(GridCell cellA, GridCell cellB)
        {
            int distX = Mathf.Abs(cellA.Position.X - cellB.Position.X);
            int distY = Mathf.Abs(cellA.Position.Y - cellB.Position.Y);

            return distX + distY;
        }

        public List<GridCell> GetReachableCells(GridPosition startPos, int moveRange, Character.Character mover = null)
        {
            GridCell startCell = _gridManager.GetCell(startPos);
            if (startCell == null)
            {
                return new List<GridCell>();
            }

            List<GridCell> reachableCells = new List<GridCell>();
            Queue<GridCell> queue = new Queue<GridCell>();
            Dictionary<GridCell, int> distanceToCell = new Dictionary<GridCell, int>();

            for (int x = 0; x < _gridManager.Width; x++)
            {
                for (int y = 0; y < _gridManager.Height; y++)
                {
                    _gridManager.Grid[x, y].ResetPathfinding();
                }
            }

            queue.Enqueue(startCell);
            distanceToCell[startCell] = 0;

            while (queue.Count > 0)
            {
                GridCell currentCell = queue.Dequeue();
                int currentDistance = distanceToCell[currentCell];

                if (currentDistance <= moveRange)
                {
                    if (!reachableCells.Contains(currentCell))
                    {
                        reachableCells.Add(currentCell);
                    }
                }

                if (currentDistance >= moveRange)
                {
                    continue;
                }

                foreach (GridCell neighbor in _gridManager.GetNeighbors(currentCell))
                {
                    if (!neighbor.IsWalkable)
                    {
                        continue;
                    }

                    if (mover != null && neighbor.IsOccupied)
                    {
                        if (neighbor.Unit.Team != mover.Team)
                        {
                            continue;
                        }
                    }

                    int newDistance = currentDistance + neighbor.MoveCost;

                    if (!distanceToCell.ContainsKey(neighbor) || newDistance < distanceToCell[neighbor])
                    {
                        distanceToCell[neighbor] = newDistance;
                        neighbor.Parent = currentCell;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            reachableCells.Remove(startCell);

            return reachableCells;
        }

        public List<GridCell> GetAttackableCells(GridPosition startPos, int attackRange, bool includeStartPos = false)
        {
            return _gridManager.GetCellsInRange(startPos, attackRange, includeStartPos);
        }

        public List<GridCell> GetSkillTargetCells(GridPosition startPos, SkillDataSO skill, Character.Character caster)
        {
            List<GridCell> targetCells = new List<GridCell>();

            switch (skill.TargetType)
            {
                case SkillTargetType.Single:
                    targetCells = _gridManager.GetCellsInRange(startPos, skill.Range, false);
                    break;

                case SkillTargetType.Area:
                    targetCells = _gridManager.GetCellsInRange(startPos, skill.Range, false);
                    break;

                case SkillTargetType.Line:
                    GridPosition[] directions = new GridPosition[]
                    {
                        new GridPosition(0, 1),
                        new GridPosition(0, -1),
                        new GridPosition(1, 0),
                        new GridPosition(-1, 0)
                    };

                    foreach (var dir in directions)
                    {
                        targetCells.AddRange(_gridManager.GetCellsInLine(startPos, dir, skill.Range));
                    }
                    break;

                case SkillTargetType.Self:
                    GridCell selfCell = _gridManager.GetCell(startPos);
                    if (selfCell != null)
                    {
                        targetCells.Add(selfCell);
                    }
                    break;

                case SkillTargetType.AllAllies:
                    for (int x = 0; x < _gridManager.Width; x++)
                    {
                        for (int y = 0; y < _gridManager.Height; y++)
                        {
                            GridCell cell = _gridManager.Grid[x, y];
                            if (cell.IsOccupied && cell.Unit.Team == caster.Team)
                            {
                                targetCells.Add(cell);
                            }
                        }
                    }
                    break;

                case SkillTargetType.AllEnemies:
                    for (int x = 0; x < _gridManager.Width; x++)
                    {
                        for (int y = 0; y < _gridManager.Height; y++)
                        {
                            GridCell cell = _gridManager.Grid[x, y];
                            if (cell.IsOccupied && cell.Unit.Team != caster.Team)
                            {
                                targetCells.Add(cell);
                            }
                        }
                    }
                    break;
            }

            return targetCells;
        }

        public int CalculatePathCost(List<GridCell> path)
        {
            if (path == null || path.Count == 0)
            {
                return 0;
            }

            int cost = 0;
            foreach (var cell in path)
            {
                cost += cell.MoveCost;
            }
            return cost;
        }
    }
}
