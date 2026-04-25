using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using System.Collections.Generic;
using System.Linq;

namespace TurnBasedTactics.Grid
{
    public class AdvancedPathfinding : MonoBehaviour
    {
        public static AdvancedPathfinding Instance;

        private GridManager _gridManager;

        [Header("路径寻路配置")]
        [SerializeField] private int _maxPathfindingIterations = 1000;
        [SerializeField] private int _maxAlternativePaths = 3;
        [SerializeField] private float _alternativePathPenalty = 1.2f;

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

        public PathfindingResult FindPathAdvanced(
            GridPosition startPos, 
            GridPosition endPos, 
            Character.Character mover,
            bool allowAlternativePaths = true,
            bool allowForcedDisplacement = false)
        {
            PathfindingResult result = new PathfindingResult();

            GridCell startCell = _gridManager.GetCell(startPos);
            GridCell endCell = _gridManager.GetCell(endPos);

            if (startCell == null || endCell == null)
            {
                result.Status = PathfindingStatus.InvalidPositions;
                return result;
            }

            if (!endCell.CanBeStoppedOn(mover))
            {
                result.Status = PathfindingStatus.TargetBlocked;
                result.StuckPosition = endCell;
                result.BlockingType = GetBlockingType(endCell, mover);
            }

            List<GridCell> mainPath = FindPathAStar(startPos, endPos, mover);
            
            if (mainPath != null && mainPath.Count > 0)
            {
                result.Status = PathfindingStatus.Success;
                result.MainPath = mainPath;
                result.TotalCost = CalculatePathCost(mainPath);

                if (allowAlternativePaths)
                {
                    result.AlternativePaths = FindAlternativePaths(startPos, endPos, mover, _maxAlternativePaths);
                }

                return result;
            }

            if (allowAlternativePaths)
            {
                List<List<GridCell>> alternativePaths = FindAlternativePaths(startPos, endPos, mover, _maxAlternativePaths);
                
                if (alternativePaths != null && alternativePaths.Count > 0)
                {
                    result.Status = PathfindingStatus.SuccessWithAlternative;
                    result.AlternativePaths = alternativePaths;
                    result.MainPath = alternativePaths[0];
                    result.TotalCost = CalculatePathCost(alternativePaths[0]);
                    return result;
                }
            }

            result.Status = PathfindingStatus.NoPathFound;
            result.StuckPosition = FindClosestReachable(startCell, endCell, mover);
            
            if (allowForcedDisplacement)
            {
                result.ForcedDisplacementTarget = FindForcedDisplacementTarget(startCell, endCell, mover);
            }

            return result;
        }

        private List<GridCell> FindPathAStar(GridPosition startPos, GridPosition endPos, Character.Character mover)
        {
            GridCell startCell = _gridManager.GetCell(startPos);
            GridCell endCell = _gridManager.GetCell(endPos);

            if (startCell == null || endCell == null)
            {
                return null;
            }

            ResetAllPathfindingData();

            List<GridCell> openSet = new List<GridCell>();
            HashSet<GridCell> closedSet = new HashSet<GridCell>();

            startCell.GCost = 0;
            startCell.HCost = CalculateHeuristic(startCell, endCell);
            startCell.Parent = null;

            openSet.Add(startCell);

            int iterations = 0;

            while (openSet.Count > 0 && iterations < _maxPathfindingIterations)
            {
                iterations++;

                GridCell currentCell = GetLowestFCostCell(openSet);

                if (currentCell == endCell)
                {
                    return RetracePath(startCell, endCell);
                }

                openSet.Remove(currentCell);
                closedSet.Add(currentCell);

                foreach (GridCell neighbor in currentCell.GetPassableNeighbors(_gridManager, mover))
                {
                    if (closedSet.Contains(neighbor))
                    {
                        continue;
                    }

                    int moveCost = currentCell.GCost + neighbor.MoveCost;

                    if (moveCost < neighbor.GCost || !openSet.Contains(neighbor))
                    {
                        neighbor.GCost = moveCost;
                        neighbor.HCost = CalculateHeuristic(neighbor, endCell);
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

        private List<List<GridCell>> FindAlternativePaths(
            GridPosition startPos, 
            GridPosition endPos, 
            Character.Character mover,
            int maxPaths)
        {
            List<List<GridCell>> paths = new List<List<GridCell>>();
            
            List<GridCell> mainPath = FindPathAStar(startPos, endPos, mover);
            if (mainPath == null || mainPath.Count == 0)
            {
                return paths;
            }

            paths.Add(mainPath);

            for (int i = 1; i < maxPaths; i++)
            {
                for (int j = 0; j < mainPath.Count - 1; j++)
                {
                    GridCell currentNode = mainPath[j];
                    GridCell nextNode = mainPath[j + 1];

                    List<GridCell> alternativeNeighbors = currentNode.GetPassableNeighbors(_gridManager, mover);
                    alternativeNeighbors.Remove(nextNode);

                    foreach (var altNeighbor in alternativeNeighbors)
                    {
                        if (paths.Any(p => p.Contains(altNeighbor)))
                        {
                            continue;
                        }

                        int originalMoveCost = altNeighbor.MoveCost;
                        altNeighbor.MoveCost = Mathf.FloorToInt(originalMoveCost * _alternativePathPenalty);

                        List<GridCell> alternativePath = FindPathAStar(startPos, endPos, mover);
                        
                        altNeighbor.MoveCost = originalMoveCost;

                        if (alternativePath != null && 
                            alternativePath.Count > 0 && 
                            !paths.Any(p => PathsAreEquivalent(p, alternativePath)))
                        {
                            paths.Add(alternativePath);
                            
                            if (paths.Count >= maxPaths)
                            {
                                return paths;
                            }
                        }
                    }
                }
            }

            return paths;
        }

        private GridCell FindClosestReachable(GridCell start, GridCell target, Character.Character mover)
        {
            GridCell closestCell = null;
            int closestDistance = int.MaxValue;

            List<GridCell> reachableCells = GetAllReachableCells(start, mover);

            foreach (var cell in reachableCells)
            {
                int distance = cell.Position.ManhattanDistance(target.Position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestCell = cell;
                }
            }

            return closestCell;
        }

        private GridCell FindForcedDisplacementTarget(GridCell start, GridCell target, Character.Character mover)
        {
            List<GridCell> candidates = new List<GridCell>();

            GridCell targetCell = _gridManager.GetCell(target.Position);
            if (targetCell != null)
            {
                List<GridCell> neighbors = targetCell.GetPassableNeighbors(_gridManager, mover);
                candidates.AddRange(neighbors);
            }

            int range = 2;
            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    GridPosition pos = new GridPosition(target.Position.X + x, target.Position.Y + y);
                    if (_gridManager.IsValidPosition(pos))
                    {
                        GridCell cell = _gridManager.GetCell(pos);
                        if (cell != null && cell.CanBeStoppedOn(mover) && !candidates.Contains(cell))
                        {
                            candidates.Add(cell);
                        }
                    }
                }
            }

            candidates.Sort((a, b) => 
                a.Position.ManhattanDistance(target.Position).CompareTo(
                b.Position.ManhattanDistance(target.Position)));

            return candidates.Count > 0 ? candidates[0] : null;
        }

        public List<GridCell> GetAllReachableCells(GridCell start, Character.Character mover)
        {
            List<GridCell> reachable = new List<GridCell>();
            HashSet<GridCell> visited = new HashSet<GridCell>();
            Queue<GridCell> queue = new Queue<GridCell>();

            queue.Enqueue(start);
            visited.Add(start);

            while (queue.Count > 0)
            {
                GridCell current = queue.Dequeue();
                reachable.Add(current);

                foreach (var neighbor in current.GetPassableNeighbors(_gridManager, mover))
                {
                    if (!visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return reachable;
        }

        public StuckDetectionResult DetectStuckSituation(Character.Character unit)
        {
            StuckDetectionResult result = new StuckDetectionResult();
            result.IsStuck = false;

            GridCell currentCell = _gridManager.GetCell(unit.GridPosition);
            if (currentCell == null)
            {
                return result;
            }

            List<GridCell> passableNeighbors = currentCell.GetPassableNeighbors(_gridManager, unit);
            List<GridCell> stoppableNeighbors = currentCell.GetStoppableNeighbors(_gridManager, unit);

            result.TotalNeighbors = passableNeighbors.Count;
            result.StoppableNeighbors = stoppableNeighbors.Count;

            if (passableNeighbors.Count == 0)
            {
                result.IsStuck = true;
                result.StuckType = StuckType.CompletelyBlocked;
                return result;
            }

            if (stoppableNeighbors.Count == 0 && passableNeighbors.Count > 0)
            {
                result.IsStuck = true;
                result.StuckType = StuckType.CanPassButNotStop;
                return result;
            }

            int enemyBlocking = 0;
            int terrainBlocking = 0;
            int allyBlocking = 0;

            GridPosition[] allDirections = new GridPosition[]
            {
                new GridPosition(0, 1),
                new GridPosition(0, -1),
                new GridPosition(1, 0),
                new GridPosition(-1, 0)
            };

            foreach (var dir in allDirections)
            {
                GridPosition neighborPos = currentCell.Position + dir;
                if (_gridManager.IsValidPosition(neighborPos))
                {
                    GridCell neighbor = _gridManager.GetCell(neighborPos);
                    if (neighbor != null)
                    {
                        if (neighbor.IsBlockedByTerrain())
                        {
                            terrainBlocking++;
                        }
                        else if (neighbor.IsBlockedByEnemy(unit.Team))
                        {
                            enemyBlocking++;
                        }
                        else if (neighbor.IsBlockedByAlly(unit.Team))
                        {
                            allyBlocking++;
                        }
                    }
                }
                else
                {
                    terrainBlocking++;
                }
            }

            result.EnemiesBlocking = enemyBlocking;
            result.TerrainBlocking = terrainBlocking;
            result.AlliesBlocking = allyBlocking;

            if (enemyBlocking >= 2)
            {
                result.IsStuck = true;
                result.StuckType = StuckType.SurroundedByEnemies;
            }
            else if (allyBlocking >= 2 && passableNeighbors.Count <= 1)
            {
                result.IsStuck = true;
                result.StuckType = StuckType.SurroundedByAllies;
            }
            else if (terrainBlocking >= 3)
            {
                result.IsStuck = true;
                result.StuckType = StuckType.TerrainCorner;
            }

            return result;
        }

        public ForcedDisplacementResult TryForceDisplacement(
            Character.Character unit,
            GridCell targetPosition,
            bool allowSwapWithAllies = true)
        {
            ForcedDisplacementResult result = new ForcedDisplacementResult();
            result.Success = false;

            StuckDetectionResult stuckInfo = DetectStuckSituation(unit);
            
            if (!stuckInfo.IsStuck)
            {
                return result;
            }

            GridCell currentCell = _gridManager.GetCell(unit.GridPosition);

            if (allowSwapWithAllies && stuckInfo.StuckType == StuckType.SurroundedByAllies)
            {
                List<GridCell> allyNeighbors = new List<GridCell>();
                GridPosition[] directions = new GridPosition[]
                {
                    new GridPosition(0, 1),
                    new GridPosition(0, -1),
                    new GridPosition(1, 0),
                    new GridPosition(-1, 0)
                };

                foreach (var dir in directions)
                {
                    GridPosition pos = currentCell.Position + dir;
                    if (_gridManager.IsValidPosition(pos))
                    {
                        GridCell neighbor = _gridManager.GetCell(pos);
                        if (neighbor != null && neighbor.IsOccupied && neighbor.Unit != null)
                        {
                            if (neighbor.Unit.Team == unit.Team)
                            {
                                allyNeighbors.Add(neighbor);
                            }
                        }
                    }
                }

                if (allyNeighbors.Count > 0)
                {
                    allyNeighbors.Sort((a, b) => 
                        a.Position.ManhattanDistance(targetPosition.Position).CompareTo(
                        b.Position.ManhattanDistance(targetPosition.Position)));

                    GridCell allyToSwap = allyNeighbors[0];
                    
                    result.Success = true;
                    result.SwapTarget = allyToSwap.Unit;
                    result.NewPosition = allyToSwap.Position;
                    result.DisplacementType = DisplacementType.SwapWithAlly;

                    return result;
                }
            }

            GridCell alternativeTarget = FindForcedDisplacementTarget(currentCell, targetPosition, unit);
            if (alternativeTarget != null)
            {
                result.Success = true;
                result.NewPosition = alternativeTarget.Position;
                result.DisplacementType = DisplacementType.MoveToAlternative;
            }

            return result;
        }

        private int CalculateHeuristic(GridCell a, GridCell b)
        {
            return a.Position.ManhattanDistance(b.Position);
        }

        private GridCell GetLowestFCostCell(List<GridCell> cells)
        {
            GridCell lowest = cells[0];
            for (int i = 1; i < cells.Count; i++)
            {
                if (cells[i].FCost < lowest.FCost || 
                    (cells[i].FCost == lowest.FCost && cells[i].HCost < lowest.HCost))
                {
                    lowest = cells[i];
                }
            }
            return lowest;
        }

        private List<GridCell> RetracePath(GridCell start, GridCell end)
        {
            List<GridCell> path = new List<GridCell>();
            GridCell current = end;

            while (current != start)
            {
                path.Add(current);
                current = current.Parent;
            }

            path.Reverse();
            return path;
        }

        private int CalculatePathCost(List<GridCell> path)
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

        private bool PathsAreEquivalent(List<GridCell> pathA, List<GridCell> pathB)
        {
            if (pathA.Count != pathB.Count)
            {
                return false;
            }

            for (int i = 0; i < pathA.Count; i++)
            {
                if (pathA[i].Position != pathB[i].Position)
                {
                    return false;
                }
            }

            return true;
        }

        private BlockingType GetBlockingType(GridCell cell, Character.Character mover)
        {
            if (!cell.IsWalkable)
            {
                return BlockingType.Terrain;
            }

            if (cell.IsOccupied && cell.Unit != null)
            {
                if (cell.Unit.Team != mover.Team)
                {
                    return BlockingType.Enemy;
                }
                else
                {
                    return BlockingType.Ally;
                }
            }

            return BlockingType.None;
        }

        private void ResetAllPathfindingData()
        {
            for (int x = 0; x < _gridManager.Width; x++)
            {
                for (int y = 0; y < _gridManager.Height; y++)
                {
                    _gridManager.Grid[x, y].ResetPathfinding();
                }
            }
        }
    }

    public enum PathfindingStatus
    {
        Success,
        SuccessWithAlternative,
        NoPathFound,
        InvalidPositions,
        TargetBlocked
    }

    public enum StuckType
    {
        NotStuck,
        CompletelyBlocked,
        CanPassButNotStop,
        SurroundedByEnemies,
        SurroundedByAllies,
        TerrainCorner
    }

    public enum BlockingType
    {
        None,
        Terrain,
        Enemy,
        Ally
    }

    public enum DisplacementType
    {
        None,
        MoveToAlternative,
        SwapWithAlly,
        PushEnemy
    }

    public class PathfindingResult
    {
        public PathfindingStatus Status;
        public List<GridCell> MainPath;
        public List<List<GridCell>> AlternativePaths;
        public int TotalCost;
        public GridCell StuckPosition;
        public GridPosition ForcedDisplacementTarget;
        public BlockingType BlockingType;
    }

    public class StuckDetectionResult
    {
        public bool IsStuck;
        public StuckType StuckType;
        public int TotalNeighbors;
        public int StoppableNeighbors;
        public int EnemiesBlocking;
        public int TerrainBlocking;
        public int AlliesBlocking;
    }

    public class ForcedDisplacementResult
    {
        public bool Success;
        public GridPosition NewPosition;
        public Character.Character SwapTarget;
        public DisplacementType DisplacementType;
    }
}
