using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using System.Collections.Generic;

namespace TurnBasedTactics.Grid
{
    public class GridCell
    {
        public GridPosition Position;
        public TerrainDataSO TerrainData;
        public Character.Character Unit;
        public bool IsWalkable;
        public bool IsOccupied;
        public int GCost;
        public int HCost;
        public GridCell Parent;

        public int FCost => GCost + HCost;
        public int MoveCost => TerrainData != null ? TerrainData.MoveCost : 1;

        public GridCell(GridPosition position, TerrainDataSO terrainData = null)
        {
            Position = position;
            TerrainData = terrainData;
            Unit = null;
            IsWalkable = terrainData != null ? !terrainData.IsBlocked : true;
            IsOccupied = false;
            GCost = 0;
            HCost = 0;
            Parent = null;
        }

        public void SetTerrain(TerrainDataSO terrainData)
        {
            TerrainData = terrainData;
            IsWalkable = terrainData != null ? !terrainData.IsBlocked : true;
        }

        public void SetUnit(Character.Character unit)
        {
            Unit = unit;
            IsOccupied = unit != null;
        }

        public int GetDefenseBonus()
        {
            return TerrainData != null ? TerrainData.DefenseBonus : 0;
        }

        public int GetAvoidanceBonus()
        {
            return TerrainData != null ? TerrainData.AvoidanceBonus : 0;
        }

        public int GetAttackBonus()
        {
            return TerrainData != null ? TerrainData.AttackBonus : 0;
        }

        public void ResetPathfinding()
        {
            GCost = 0;
            HCost = 0;
            Parent = null;
        }

        public bool CanBePassedBy(Character.Character mover)
        {
            if (!IsWalkable)
                return false;

            if (!IsOccupied)
                return true;

            if (Unit == null)
                return true;

            if (Unit == mover)
                return true;

            if (Unit.Team == mover.Team)
                return true;

            return false;
        }

        public bool CanBeStoppedOn(Character.Character mover)
        {
            if (!IsWalkable)
                return false;

            if (!IsOccupied)
                return true;

            if (Unit == null)
                return true;

            if (Unit == mover)
                return true;

            return false;
        }

        public bool IsBlockedByTerrain()
        {
            return TerrainData != null && TerrainData.IsBlocked;
        }

        public bool IsBlockedByEnemy(Team moverTeam)
        {
            if (!IsOccupied)
                return false;

            if (Unit == null)
                return false;

            return Unit.Team != moverTeam;
        }

        public bool IsBlockedByAlly(Team moverTeam)
        {
            if (!IsOccupied)
                return false;

            if (Unit == null)
                return false;

            return Unit.Team == moverTeam;
        }

        public List<GridCell> GetPassableNeighbors(GridManager gridManager, Character.Character mover)
        {
            List<GridCell> neighbors = new List<GridCell>();
            
            GridPosition[] directions = new GridPosition[]
            {
                new GridPosition(0, 1),
                new GridPosition(0, -1),
                new GridPosition(1, 0),
                new GridPosition(-1, 0)
            };

            foreach (var dir in directions)
            {
                GridPosition neighborPos = Position + dir;
                if (gridManager.IsValidPosition(neighborPos))
                {
                    GridCell neighbor = gridManager.GetCell(neighborPos);
                    if (neighbor != null && neighbor.CanBePassedBy(mover))
                    {
                        neighbors.Add(neighbor);
                    }
                }
            }

            return neighbors;
        }

        public List<GridCell> GetStoppableNeighbors(GridManager gridManager, Character.Character mover)
        {
            List<GridCell> neighbors = new List<GridCell>();
            
            GridPosition[] directions = new GridPosition[]
            {
                new GridPosition(0, 1),
                new GridPosition(0, -1),
                new GridPosition(1, 0),
                new GridPosition(-1, 0)
            };

            foreach (var dir in directions)
            {
                GridPosition neighborPos = Position + dir;
                if (gridManager.IsValidPosition(neighborPos))
                {
                    GridCell neighbor = gridManager.GetCell(neighborPos);
                    if (neighbor != null && neighbor.CanBeStoppedOn(mover))
                    {
                        neighbors.Add(neighbor);
                    }
                }
            }

            return neighbors;
        }

        public GridCellSaveData GetSaveData()
        {
            return new GridCellSaveData
            {
                PositionX = Position.X,
                PositionY = Position.Y,
                TerrainTypeId = TerrainData != null ? (int)TerrainData.TerrainType : -1,
                IsWalkable = IsWalkable,
                IsOccupied = IsOccupied,
                UnitInstanceId = Unit != null ? Unit.GetInstanceID() : -1
            };
        }
    }

    [System.Serializable]
    public class GridCellSaveData
    {
        public int PositionX;
        public int PositionY;
        public int TerrainTypeId;
        public bool IsWalkable;
        public bool IsOccupied;
        public int UnitInstanceId;
    }
}
