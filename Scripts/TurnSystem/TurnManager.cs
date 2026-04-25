using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.Character;
using TurnBasedTactics.SaveSystem;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TurnBasedTactics.TurnSystem
{
    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance;

        [Header("回合配置")]
        [SerializeField] private int _currentTurn = 1;
        [SerializeField] private TurnPhase _currentPhase = TurnPhase.StartTurn;
        [SerializeField] private Team _currentTeam = Team.Player;

        [Header("事件")]
        public event Action<int> OnTurnChanged;
        public event Action<TurnPhase> OnPhaseChanged;
        public event Action<Team> OnTeamTurnStarted;
        public event Action<Team> OnTeamTurnEnded;
        public event Action OnBattleEnded;

        private List<Character> _allUnits = new List<Character>();
        private List<Character> _playerUnits = new List<Character>();
        private List<Character> _enemyUnits = new List<Character>();
        private Character _currentUnit;
        private bool _isBattleActive = false;
        private bool _isPaused = false;

        private int _currentCharacterIndex = 0;
        private List<int> _unitsThatMovedThisTurn = new List<int>();
        private List<int> _unitsThatActedThisTurn = new List<int>();

        public int CurrentTurn => _currentTurn;
        public TurnPhase CurrentPhase => _currentPhase;
        public Team CurrentTeam => _currentTeam;
        public Character CurrentUnit => _currentUnit;
        public bool IsBattleActive => _isBattleActive;
        public List<Character> AllUnits => _allUnits;
        public List<Character> PlayerUnits => _playerUnits;
        public List<Character> EnemyUnits => _enemyUnits;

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

        public void InitializeBattle(List<Character> playerUnits, List<Character> enemyUnits)
        {
            _playerUnits = new List<Character>(playerUnits);
            _enemyUnits = new List<Character>(enemyUnits);
            _allUnits = new List<Character>();
            _allUnits.AddRange(_playerUnits);
            _allUnits.AddRange(_enemyUnits);

            _currentTurn = 1;
            _currentPhase = TurnPhase.StartTurn;
            _currentTeam = Team.Player;
            _currentCharacterIndex = 0;
            _isBattleActive = true;

            _unitsThatMovedThisTurn.Clear();
            _unitsThatActedThisTurn.Clear();

            foreach (var unit in _allUnits)
            {
                unit.InitializeForBattle();
            }

            OnTurnChanged?.Invoke(_currentTurn);
            OnPhaseChanged?.Invoke(_currentPhase);

            StartBattle();
        }

        private void StartBattle()
        {
            StartPlayerTurn();
        }

        private void StartPlayerTurn()
        {
            _currentPhase = TurnPhase.PlayerTurn;
            _currentTeam = Team.Player;
            _currentCharacterIndex = 0;
            
            _unitsThatMovedThisTurn.Clear();
            _unitsThatActedThisTurn.Clear();

            OnPhaseChanged?.Invoke(_currentPhase);
            OnTeamTurnStarted?.Invoke(_currentTeam);

            foreach (var unit in _playerUnits)
            {
                unit.ResetActionPoints();
                unit.ResetMovementPoints();
            }

            SelectNextUnit();
        }

        private void StartEnemyTurn()
        {
            _currentPhase = TurnPhase.EnemyTurn;
            _currentTeam = Team.Enemy;
            _currentCharacterIndex = 0;

            _unitsThatMovedThisTurn.Clear();
            _unitsThatActedThisTurn.Clear();

            OnPhaseChanged?.Invoke(_currentPhase);
            OnTeamTurnStarted?.Invoke(_currentTeam);

            foreach (var unit in _enemyUnits)
            {
                unit.ResetActionPoints();
                unit.ResetMovementPoints();
            }

            if (AI.AIManager.Instance != null)
            {
                AI.AIManager.Instance.StartEnemyTurn();
            }
            else
            {
                StartCoroutine(ProcessEnemyTurn());
            }
        }

        private System.Collections.IEnumerator ProcessEnemyTurn()
        {
            foreach (var enemy in _enemyUnits)
            {
                if (enemy.IsAlive && _isBattleActive)
                {
                    _currentUnit = enemy;
                    
                    yield return new WaitForSeconds(0.5f);
                    
                    if (CheckBattleEnd())
                    {
                        yield break;
                    }
                }
            }

            EndCurrentTurn();
        }

        public void EndEnemyTurn()
        {
            OnTeamTurnEnded?.Invoke(_currentTeam);
            EndTurnPhase();
        }

        public void EndCurrentTurn()
        {
            OnTeamTurnEnded?.Invoke(_currentTeam);

            if (_currentTeam == Team.Player)
            {
                StartEnemyTurn();
            }
            else
            {
                EndTurnPhase();
            }
        }

        private void EndTurnPhase()
        {
            _currentPhase = TurnPhase.EndTurn;
            OnPhaseChanged?.Invoke(_currentPhase);

            foreach (var unit in _allUnits)
            {
                if (unit.IsAlive)
                {
                    unit.ApplyEndTurnEffects();
                }
            }

            if (CheckBattleEnd())
            {
                return;
            }

            StartNewTurn();
        }

        private void StartNewTurn()
        {
            _currentTurn++;
            _currentPhase = TurnPhase.StartTurn;

            OnTurnChanged?.Invoke(_currentTurn);
            OnPhaseChanged?.Invoke(_currentPhase);

            foreach (var unit in _allUnits)
            {
                if (unit.IsAlive)
                {
                    unit.ApplyStartTurnEffects();
                }
            }

            StartPlayerTurn();
        }

        public bool SelectUnit(Character unit)
        {
            if (!_isBattleActive || unit == null)
            {
                return false;
            }

            if (unit.Team != _currentTeam)
            {
                return false;
            }

            if (!unit.CanAct())
            {
                return false;
            }

            _currentUnit = unit;
            return true;
        }

        public bool SelectNextUnit()
        {
            List<Character> currentTeamUnits = _currentTeam == Team.Player ? _playerUnits : _enemyUnits;

            foreach (var unit in currentTeamUnits)
            {
                if (unit.IsAlive && unit.CanAct())
                {
                    _currentUnit = unit;
                    return true;
                }
            }

            _currentUnit = null;
            return false;
        }

        public bool HasActableUnits(Team team)
        {
            List<Character> teamUnits = team == Team.Player ? _playerUnits : _enemyUnits;

            foreach (var unit in teamUnits)
            {
                if (unit.IsAlive && unit.CanAct())
                {
                    return true;
                }
            }

            return false;
        }

        public void RegisterUnit(Character unit)
        {
            if (!_allUnits.Contains(unit))
            {
                _allUnits.Add(unit);
                if (unit.Team == Team.Player)
                {
                    _playerUnits.Add(unit);
                }
                else if (unit.Team == Team.Enemy)
                {
                    _enemyUnits.Add(unit);
                }
            }
        }

        public void UnregisterUnit(Character unit)
        {
            _allUnits.Remove(unit);
            _playerUnits.Remove(unit);
            _enemyUnits.Remove(unit);
        }

        public bool CheckBattleEnd()
        {
            bool playerAllDead = true;
            bool enemyAllDead = true;

            foreach (var unit in _playerUnits)
            {
                if (unit.IsAlive)
                {
                    playerAllDead = false;
                    break;
                }
            }

            foreach (var unit in _enemyUnits)
            {
                if (unit.IsAlive)
                {
                    enemyAllDead = false;
                    break;
                }
            }

            if (enemyAllDead)
            {
                EndBattle(VictoryConditionType.DefeatAllEnemies);
                return true;
            }

            if (playerAllDead)
            {
                EndBattle(DefeatConditionType.AllPlayerUnitsDefeated);
                return true;
            }

            return false;
        }

        private void EndBattle(object result)
        {
            _isBattleActive = false;

            if (result is VictoryConditionType)
            {
                _currentPhase = TurnPhase.Victory;
                Debug.Log($"Battle Victory! Reason: {result}");
            }
            else if (result is DefeatConditionType)
            {
                _currentPhase = TurnPhase.Defeat;
                Debug.Log($"Battle Defeat! Reason: {result}");
            }

            OnPhaseChanged?.Invoke(_currentPhase);
            OnBattleEnded?.Invoke();
        }

        public void PauseBattle()
        {
            _isPaused = true;
            Time.timeScale = 0;
        }

        public void ResumeBattle()
        {
            _isPaused = false;
            Time.timeScale = 1;
        }

        public int GetAliveUnitCount(Team team)
        {
            int count = 0;
            List<Character> teamUnits = team == Team.Player ? _playerUnits : _enemyUnits;

            foreach (var unit in teamUnits)
            {
                if (unit.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }

        public List<Character> GetAliveUnits(Team team)
        {
            List<Character> aliveUnits = new List<Character>();
            List<Character> teamUnits = team == Team.Player ? _playerUnits : _enemyUnits;

            foreach (var unit in teamUnits)
            {
                if (unit.IsAlive)
                {
                    aliveUnits.Add(unit);
                }
            }

            return aliveUnits;
        }

        public void RecordUnitMoved(Character unit)
        {
            if (unit != null && !_unitsThatMovedThisTurn.Contains(unit.GetInstanceID()))
            {
                _unitsThatMovedThisTurn.Add(unit.GetInstanceID());
            }
        }

        public void RecordUnitActed(Character unit)
        {
            if (unit != null && !_unitsThatActedThisTurn.Contains(unit.GetInstanceID()))
            {
                _unitsThatActedThisTurn.Add(unit.GetInstanceID());
            }
        }

        public TurnSystemSaveData GetSaveData()
        {
            TurnSystemSaveData data = new TurnSystemSaveData
            {
                CurrentTurnNumber = _currentTurn,
                CurrentPhase = (int)_currentPhase,
                CurrentTurnPhase = (int)_currentPhase,
                CurrentCharacterIndex = _currentCharacterIndex,
                IsPlayerTurn = _currentTeam == Team.Player,
                IsInCombat = _isBattleActive,
                TurnCount = _currentTurn,
                UnitsThatMovedThisTurn = _unitsThatMovedThisTurn.ToList(),
                UnitsThatActedThisTurn = _unitsThatActedThisTurn.ToList()
            };

            return data;
        }

        public void LoadSaveData(TurnSystemSaveData data)
        {
            if (data == null)
            {
                return;
            }

            _currentTurn = data.CurrentTurnNumber;
            _currentPhase = (TurnPhase)data.CurrentPhase;
            _currentCharacterIndex = data.CurrentCharacterIndex;
            _isBattleActive = data.IsInCombat;
            _currentTeam = data.IsPlayerTurn ? Team.Player : Team.Enemy;

            _unitsThatMovedThisTurn = data.UnitsThatMovedThisTurn != null 
                ? new List<int>(data.UnitsThatMovedThisTurn) 
                : new List<int>();
            
            _unitsThatActedThisTurn = data.UnitsThatActedThisTurn != null 
                ? new List<int>(data.UnitsThatActedThisTurn) 
                : new List<int>();
        }

        public CombatSaveData GetCombatSaveData(int levelIndex = 0, string levelName = "")
        {
            CombatSaveData data = new CombatSaveData
            {
                CurrentTurnNumber = _currentTurn,
                CurrentPhase = (int)_currentPhase,
                CurrentTurnPhase = (int)_currentPhase,
                CurrentCharacterIndex = _currentCharacterIndex,
                LevelIndex = levelIndex,
                LevelName = levelName,
                TurnCount = _currentTurn,
                IsInCombat = _isBattleActive,
                IsPlayerTurn = _currentTeam == Team.Player,
                UnitsThatMovedThisTurn = _unitsThatMovedThisTurn.ToList(),
                UnitsThatActedThisTurn = _unitsThatActedThisTurn.ToList()
            };

            data.PlayerUnits = new List<UnitSaveData>();
            foreach (var unit in _playerUnits)
            {
                if (unit != null)
                {
                    data.PlayerUnits.Add(unit.GetSaveData());
                }
            }

            data.EnemyUnits = new List<UnitSaveData>();
            foreach (var unit in _enemyUnits)
            {
                if (unit != null)
                {
                    data.EnemyUnits.Add(unit.GetSaveData());
                }
            }

            if (AI.AIManager.Instance != null)
            {
                data.AIManagerData = AI.AIManager.Instance.GetSaveData();
            }

            return data;
        }
    }

    public enum VictoryConditionType
    {
        DefeatAllEnemies,
        ReachTarget,
        SurviveTurns,
        DefeatSpecificEnemy
    }

    public enum DefeatConditionType
    {
        AllPlayerUnitsDefeated,
        TurnsExpired,
        SpecificUnitDefeated
    }
}
