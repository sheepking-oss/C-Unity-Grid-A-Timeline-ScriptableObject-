using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using System.Collections.Generic;

namespace TurnBasedTactics.SaveSystem
{
    [System.Serializable]
    public class CombatSaveData
    {
        public int CurrentTurnNumber;
        public int CurrentPhase;
        public int CurrentTurnPhase;
        public int CurrentCharacterIndex;
        
        public List<UnitSaveData> PlayerUnits;
        public List<UnitSaveData> EnemyUnits;
        
        public AIManagerSaveData AIManagerData;
        
        public GridSaveData GridData;
        
        public int LevelIndex;
        public string LevelName;
        
        public int TurnCount;
        
        public List<int> UnitsThatMovedThisTurn;
        public List<int> UnitsThatActedThisTurn;
        
        public bool IsInCombat;
        public bool IsPlayerTurn;
    }

    [System.Serializable]
    public class UnitSaveData
    {
        public int InstanceId;
        public string CharacterDataId;
        public string DisplayName;
        
        public GridPositionSaveData Position;
        public Team Team;
        public CharacterClass Class;
        
        public int Level;
        public int Experience;
        public int ExperienceToNextLevel;
        
        public int MaxHP;
        public int CurrentHP;
        public int MaxMP;
        public int CurrentMP;
        
        public int Attack;
        public int Defense;
        public int MagicAttack;
        public int MagicDefense;
        public int Speed;
        public int MoveRange;
        public int AttackRange;
        
        public bool IsAlive;
        public bool HasMoved;
        public bool HasActed;
        
        public List<ConditionSaveData> Conditions;
        public List<SkillSaveData> Skills;
        public List<EquipmentSaveData> Equipment;
        
        public float PositionX;
        public float PositionY;
        public float PositionZ;
        
        public AIControllerSaveData AIControllerData;
    }

    [System.Serializable]
    public class GridPositionSaveData
    {
        public int X;
        public int Y;
        
        public static implicit operator GridPositionSaveData(GridPosition pos)
        {
            return new GridPositionSaveData { X = pos.X, Y = pos.Y };
        }
        
        public static implicit operator GridPosition(GridPositionSaveData saveData)
        {
            return new GridPosition(saveData.X, saveData.Y);
        }
    }

    [System.Serializable]
    public class ConditionSaveData
    {
        public int ConditionType;
        public int Duration;
        public int StackCount;
        public int CasterInstanceId;
    }

    [System.Serializable]
    public class SkillSaveData
    {
        public string SkillDataId;
        public string SkillName;
        public int Level;
        public int CurrentCooldown;
        public int Experience;
        public bool IsBasicAttack;
    }

    [System.Serializable]
    public class EquipmentSaveData
    {
        public string EquipmentDataId;
        public int SlotType;
    }

    [System.Serializable]
    public class GridSaveData
    {
        public int Width;
        public int Height;
        public List<GridCellSaveData> Cells;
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

    [System.Serializable]
    public class AIControllerSaveData
    {
        public int AIType;
        public float Aggressiveness;
        public float SelfPreservation;
        public float SupportPriority;
        public int CurrentRetryCount;
    }

    [System.Serializable]
    public class TurnSystemSaveData
    {
        public int CurrentTurnNumber;
        public int CurrentPhase;
        public int CurrentTurnPhase;
        public int CurrentCharacterIndex;
        public bool IsPlayerTurn;
        public bool IsInCombat;
        public int TurnCount;
        public List<int> UnitsThatMovedThisTurn;
        public List<int> UnitsThatActedThisTurn;
    }

    public static class SaveDataExtensions
    {
        public static GridPosition ToGridPosition(this GridPositionSaveData saveData)
        {
            return new GridPosition(saveData.X, saveData.Y);
        }

        public static GridPositionSaveData ToSaveData(this GridPosition pos)
        {
            return new GridPositionSaveData { X = pos.X, Y = pos.Y };
        }
    }
}
