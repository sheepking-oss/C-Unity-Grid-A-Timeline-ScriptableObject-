using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using System.Collections.Generic;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewLevel", menuName = "TurnBasedTactics/Level Data")]
    public class LevelDataSO : BaseSO
    {
        [Header("关卡信息")]
        [SerializeField] private int _levelNumber;
        [SerializeField] private string _chapterName;
        [SerializeField] private int _difficulty;
        
        [Header("地图配置")]
        [SerializeField] private int _mapWidth = 10;
        [SerializeField] private int _mapHeight = 10;
        [SerializeField] private List<TerrainTileData> _terrainData;
        
        [Header("敌方单位")]
        [SerializeField] private List<EnemySpawnData> _enemySpawns;
        
        [Header("玩家单位")]
        [SerializeField] private List<PlayerSpawnData> _playerSpawns;
        [SerializeField] private int _maxDeployableUnits = 4;
        
        [Header("对话数据")]
        [SerializeField] private DialogueDataSO _preBattleDialogue;
        [SerializeField] private DialogueDataSO _postBattleDialogue;
        [SerializeField] private DialogueDataSO _defeatDialogue;
        
        [Header("胜利条件")]
        [SerializeField] private List<VictoryCondition> _victoryConditions;
        [SerializeField] private List<DefeatCondition> _defeatConditions;
        
        [Header("奖励")]
        [SerializeField] private int _baseExperienceReward = 100;
        [SerializeField] private int _goldReward = 500;
        [SerializeField] private List<EquipmentDataSO> _possibleEquipmentDrops;
        [SerializeField] private List<SkillDataSO> _unlockedSkills;
        
        [Header("下一关")]
        [SerializeField] private LevelDataSO _nextLevel;
        [SerializeField] private bool _isFinalLevel = false;

        public int LevelNumber => _levelNumber;
        public string ChapterName => _chapterName;
        public int Difficulty => _difficulty;
        public int MapWidth => _mapWidth;
        public int MapHeight => _mapHeight;
        public List<TerrainTileData> TerrainData => _terrainData;
        public List<EnemySpawnData> EnemySpawns => _enemySpawns;
        public List<PlayerSpawnData> PlayerSpawns => _playerSpawns;
        public int MaxDeployableUnits => _maxDeployableUnits;
        public DialogueDataSO PreBattleDialogue => _preBattleDialogue;
        public DialogueDataSO PostBattleDialogue => _postBattleDialogue;
        public DialogueDataSO DefeatDialogue => _defeatDialogue;
        public List<VictoryCondition> VictoryConditions => _victoryConditions;
        public List<DefeatCondition> DefeatConditions => _defeatConditions;
        public int BaseExperienceReward => _baseExperienceReward;
        public int GoldReward => _goldReward;
        public List<EquipmentDataSO> PossibleEquipmentDrops => _possibleEquipmentDrops;
        public List<SkillDataSO> UnlockedSkills => _unlockedSkills;
        public LevelDataSO NextLevel => _nextLevel;
        public bool IsFinalLevel => _isFinalLevel;
    }

    [System.Serializable]
    public struct TerrainTileData
    {
        public int X;
        public int Y;
        public TerrainType TerrainType;
    }

    [System.Serializable]
    public struct EnemySpawnData
    {
        public CharacterDataSO EnemyData;
        public GridPosition SpawnPosition;
        public int LevelBonus;
        public List<EquipmentDataSO> StartingEquipment;
    }

    [System.Serializable]
    public struct PlayerSpawnData
    {
        public GridPosition SpawnPosition;
    }

    [System.Serializable]
    public struct VictoryCondition
    {
        public VictoryConditionType ConditionType;
        public CharacterDataSO TargetCharacter;
        public GridPosition TargetPosition;
        public int TurnLimit;
        public int TargetCount;
    }

    [System.Serializable]
    public struct DefeatCondition
    {
        public DefeatConditionType ConditionType;
        public CharacterDataSO TargetCharacter;
        public int TurnLimit;
    }

    public enum VictoryConditionType
    {
        DefeatAllEnemies,
        DefeatSpecificEnemy,
        ReachSpecificPosition,
        DefeatEnemiesInArea,
        SurviveTurns,
        ProtectSpecificUnit
    }

    public enum DefeatConditionType
    {
        AllPlayerUnitsDefeated,
        SpecificUnitDefeated,
        TurnLimitExceeded,
        EnemyReachesPosition
    }
}
