using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.AI;
using TurnBasedTactics.Skills;
using TurnBasedTactics.Movement;
using TurnBasedTactics.TurnSystem;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Campaign
{
    public class CampaignManager : MonoBehaviour
    {
        public static CampaignManager Instance;

        [Header("战役进度")]
        [SerializeField] private int _currentLevelIndex = 0;
        [SerializeField] private int _maxUnlockedLevel = 0;
        [SerializeField] private int _totalGold = 1000;
        
        [Header("关卡数据")]
        [SerializeField] private List<LevelDataSO> _campaignLevels;
        
        [Header("玩家单位")]
        [SerializeField] private List<Character.Character> _playerRoster;
        
        [Header("预制体")]
        [SerializeField] private GameObject _characterPrefab;

        private LevelDataSO _currentLevelData;
        private List<Character.Character> _deployedPlayerUnits;
        private List<Character.Character> _spawnedEnemyUnits;
        private BattleState _currentBattleState = BattleState.None;

        public event Action<LevelDataSO> OnLevelStarted;
        public event Action<BattleResult> OnBattleEnded;
        public event Action<int> OnLevelUnlocked;
        public event Action<int> OnGoldChanged;
        public event Action OnCampaignCompleted;

        public int CurrentLevelIndex => _currentLevelIndex;
        public int MaxUnlockedLevel => _maxUnlockedLevel;
        public int TotalGold => _totalGold;
        public List<LevelDataSO> CampaignLevels => _campaignLevels;
        public List<Character.Character> PlayerRoster => _playerRoster;
        public BattleState CurrentBattleState => _currentBattleState;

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

        public void Initialize(List<CharacterDataSO> playerCharacters)
        {
            _playerRoster = new List<Character.Character>();

            foreach (var charData in playerCharacters)
            {
                if (charData != null)
                {
                    Character.Character newCharacter = CreateCharacter(charData, Team.Player);
                    _playerRoster.Add(newCharacter);
                }
            }
        }

        private Character.Character CreateCharacter(CharacterDataSO charData, Team team)
        {
            GameObject charObject = Instantiate(_characterPrefab);
            charObject.name = charData.DisplayName;

            Character.Character character = charObject.GetComponent<Character.Character>();
            if (character == null)
            {
                // 根据职业添加不同的脚本
                switch (charData.CharacterClass)
                {
                    case CharacterClass.Warrior:
                        character = charObject.AddComponent<Warrior>();
                        break;
                    case CharacterClass.Archer:
                        character = charObject.AddComponent<Archer>();
                        break;
                    case CharacterClass.Mage:
                        character = charObject.AddComponent<Mage>();
                        break;
                    case CharacterClass.Healer:
                        character = charObject.AddComponent<Healer>();
                        break;
                    default:
                        character = charObject.AddComponent<Character.Character>();
                        break;
                }
            }

            character.Initialize(charData, team, new GridPosition(0, 0));

            return character;
        }

        public bool StartLevel(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= _campaignLevels.Count)
            {
                Debug.LogError($"Invalid level index: {levelIndex}");
                return false;
            }

            if (levelIndex > _maxUnlockedLevel)
            {
                Debug.LogError($"Level {levelIndex} is not unlocked!");
                return false;
            }

            _currentLevelIndex = levelIndex;
            _currentLevelData = _campaignLevels[levelIndex];

            // 显示战前对话
            if (_currentLevelData.PreBattleDialogue != null)
            {
                StartCoroutine(ShowPreBattleDialogueAndStart());
            }
            else
            {
                StartBattle();
            }

            return true;
        }

        private System.Collections.IEnumerator ShowPreBattleDialogueAndStart()
        {
            // TODO: 显示战前对话
            yield return new WaitForSeconds(0.5f);
            StartBattle();
        }

        private void StartBattle()
        {
            _currentBattleState = BattleState.InProgress;
            OnLevelStarted?.Invoke(_currentLevelData);

            // 初始化网格
            GridManager.Instance.InitializeFromLevelData(_currentLevelData);

            // 生成敌人
            SpawnEnemies();

            // 生成玩家单位（这里使用默认位置，实际应该让玩家选择部署）
            SpawnPlayerUnits();

            // 初始化AI
            AIManager.Instance.Initialize(_spawnedEnemyUnits, _deployedPlayerUnits);

            // 初始化回合系统
            TurnManager.Instance.InitializeBattle(_deployedPlayerUnits, _spawnedEnemyUnits);

            // 订阅事件
            TurnManager.Instance.OnBattleEnded += OnBattleEndedInternal;
        }

        private void SpawnEnemies()
        {
            _spawnedEnemyUnits = new List<Character.Character>();

            foreach (var enemySpawn in _currentLevelData.EnemySpawns)
            {
                if (enemySpawn.EnemyData == null)
                {
                    continue;
                }

                Character.Character enemy = CreateCharacter(enemySpawn.EnemyData, Team.Enemy);
                
                // 应用等级加成
                if (enemySpawn.LevelBonus > 0)
                {
                    for (int i = 0; i < enemySpawn.LevelBonus; i++)
                    {
                        enemy.AddExperience(1000); // 直接升级
                    }
                }

                // 放置在网格上
                enemy.SetPosition(enemySpawn.SpawnPosition);
                GridCell cell = GridManager.Instance.GetCell(enemySpawn.SpawnPosition);
                if (cell != null)
                {
                    cell.SetUnit(enemy);
                }

                _spawnedEnemyUnits.Add(enemy);
            }
        }

        private void SpawnPlayerUnits()
        {
            _deployedPlayerUnits = new List<Character.Character>();

            // 简单实现：选择前N个玩家单位
            int unitsToDeploy = Mathf.Min(_playerRoster.Count, _currentLevelData.MaxDeployableUnits);

            for (int i = 0; i < unitsToDeploy; i++)
            {
                Character.Character playerUnit = _playerRoster[i];
                
                if (i < _currentLevelData.PlayerSpawns.Count)
                {
                    GridPosition spawnPos = _currentLevelData.PlayerSpawns[i].SpawnPosition;
                    playerUnit.SetPosition(spawnPos);
                    
                    GridCell cell = GridManager.Instance.GetCell(spawnPos);
                    if (cell != null)
                    {
                        cell.SetUnit(playerUnit);
                    }

                    _deployedPlayerUnits.Add(playerUnit);
                }
            }
        }

        private void OnBattleEndedInternal()
        {
            TurnSystem.TurnPhase phase = TurnManager.Instance.CurrentPhase;
            BattleResult result = new BattleResult();

            if (phase == TurnSystem.TurnPhase.Victory)
            {
                result.Victory = true;
                _currentBattleState = BattleState.Victory;

                // 计算奖励
                result.ExperienceGained = CalculateExperienceReward();
                result.GoldGained = CalculateGoldReward();

                // 分配经验
                foreach (var unit in _deployedPlayerUnits)
                {
                    if (unit.IsAlive)
                    {
                        unit.AddExperience(result.ExperienceGained);
                    }
                }

                // 增加金币
                _totalGold += result.GoldGained;
                OnGoldChanged?.Invoke(_totalGold);

                // 解锁下一关
                if (_currentLevelIndex + 1 < _campaignLevels.Count && _currentLevelIndex + 1 > _maxUnlockedLevel)
                {
                    _maxUnlockedLevel = _currentLevelIndex + 1;
                    OnLevelUnlocked?.Invoke(_maxUnlockedLevel);
                }

                // 检查是否完成战役
                if (_currentLevelData.IsFinalLevel)
                {
                    OnCampaignCompleted?.Invoke();
                }

                // 显示战后对话
                if (_currentLevelData.PostBattleDialogue != null)
                {
                    // TODO: 显示战后对话
                }
            }
            else if (phase == TurnSystem.TurnPhase.Defeat)
            {
                result.Victory = false;
                _currentBattleState = BattleState.Defeat;

                // 显示失败对话
                if (_currentLevelData.DefeatDialogue != null)
                {
                    // TODO: 显示失败对话
                }
            }

            // 清理战场
            CleanupBattle();

            OnBattleEnded?.Invoke(result);
        }

        private int CalculateExperienceReward()
        {
            int baseExp = _currentLevelData.BaseExperienceReward;
            int aliveUnits = 0;

            foreach (var unit in _deployedPlayerUnits)
            {
                if (unit.IsAlive)
                {
                    aliveUnits++;
                }
            }

            // 存活单位越多，获得的经验越多
            float survivalBonus = 1f + (aliveUnits * 0.1f);
            return Mathf.FloorToInt(baseExp * survivalBonus);
        }

        private int CalculateGoldReward()
        {
            int baseGold = _currentLevelData.GoldReward;

            // 检查是否有装备掉落
            if (_currentLevelData.PossibleEquipmentDrops != null && _currentLevelData.PossibleEquipmentDrops.Count > 0)
            {
                // 简单实现：随机掉落一件装备
                if (UnityEngine.Random.value < 0.5f)
                {
                    int index = UnityEngine.Random.Range(0, _currentLevelData.PossibleEquipmentDrops.Count);
                    var droppedItem = _currentLevelData.PossibleEquipmentDrops[index];
                    Debug.Log($"Dropped equipment: {droppedItem.DisplayName}");
                    // TODO: 添加到玩家物品栏
                }
            }

            return baseGold;
        }

        private void CleanupBattle()
        {
            // 取消订阅事件
            TurnManager.Instance.OnBattleEnded -= OnBattleEndedInternal;

            // 从网格中移除敌人
            foreach (var enemy in _spawnedEnemyUnits)
            {
                GridCell cell = GridManager.Instance.GetCell(enemy.GridPosition);
                if (cell != null)
                {
                    cell.SetUnit(null);
                }
            }

            // 从网格中移除玩家单位
            foreach (var player in _deployedPlayerUnits)
            {
                GridCell cell = GridManager.Instance.GetCell(player.GridPosition);
                if (cell != null)
                {
                    cell.SetUnit(null);
                }
            }

            _currentBattleState = BattleState.None;
        }

        public void RetryLevel()
        {
            StartLevel(_currentLevelIndex);
        }

        public void NextLevel()
        {
            if (_currentLevelIndex + 1 < _campaignLevels.Count && _currentLevelIndex + 1 <= _maxUnlockedLevel)
            {
                StartLevel(_currentLevelIndex + 1);
            }
        }

        public void AddGold(int amount)
        {
            _totalGold += amount;
            OnGoldChanged?.Invoke(_totalGold);
        }

        public bool SpendGold(int amount)
        {
            if (_totalGold >= amount)
            {
                _totalGold -= amount;
                OnGoldChanged?.Invoke(_totalGold);
                return true;
            }
            return false;
        }

        public void AddCharacterToRoster(Character.Character character)
        {
            if (!_playerRoster.Contains(character))
            {
                _playerRoster.Add(character);
            }
        }

        public void RemoveCharacterFromRoster(Character.Character character)
        {
            _playerRoster.Remove(character);
        }

        public CampaignSaveData GetSaveData()
        {
            CampaignSaveData saveData = new CampaignSaveData
            {
                CurrentLevelIndex = _currentLevelIndex,
                MaxUnlockedLevel = _maxUnlockedLevel,
                TotalGold = _totalGold
            };

            // 保存玩家单位数据
            saveData.PlayerUnitData = new List<CharacterSaveData>();
            foreach (var unit in _playerRoster)
            {
                saveData.PlayerUnitData.Add(new CharacterSaveData
                {
                    CharacterDataId = unit.CharacterData?.Id ?? "",
                    Level = unit.CurrentLevel,
                    Experience = unit.CurrentExperience,
                    CurrentHP = unit.CurrentHP,
                    CurrentMP = unit.CurrentMP
                });
            }

            return saveData;
        }

        public void LoadSaveData(CampaignSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            _currentLevelIndex = saveData.CurrentLevelIndex;
            _maxUnlockedLevel = saveData.MaxUnlockedLevel;
            _totalGold = saveData.TotalGold;

            // TODO: 加载玩家单位数据
        }
    }

    public enum BattleState
    {
        None,
        InProgress,
        Victory,
        Defeat
    }

    public struct BattleResult
    {
        public bool Victory;
        public int ExperienceGained;
        public int GoldGained;
        public List<Equipment.EquipmentDataSO> ItemsDropped;
    }

    [System.Serializable]
    public class CampaignSaveData
    {
        public int CurrentLevelIndex;
        public int MaxUnlockedLevel;
        public int TotalGold;
        public List<CharacterSaveData> PlayerUnitData;
    }

    [System.Serializable]
    public class CharacterSaveData
    {
        public string CharacterDataId;
        public int Level;
        public int Experience;
        public int CurrentHP;
        public int CurrentMP;
    }
}
