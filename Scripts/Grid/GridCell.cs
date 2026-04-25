using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;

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
    }
}
