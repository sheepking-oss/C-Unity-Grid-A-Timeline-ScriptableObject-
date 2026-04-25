using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.Character;
using System;
using System.Collections.Generic;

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
            _isBattleActive = true;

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
            OnPhaseChanged?.Invoke(_currentPhase);
            OnTeamTurnStarted?.Invoke(_currentTeam);

            // 恢复所有玩家单位的行动点数
            foreach (var unit in _playerUnits)
            {
                unit.ResetActionPoints();
                unit.ResetMovementPoints();
            }

            // 选择第一个可行动的单位
            SelectNextUnit();
        }

        private void StartEnemyTurn()
        {
            _currentPhase = TurnPhase.EnemyTurn;
            _currentTeam = Team.Enemy;
            OnPhaseChanged?.Invoke(_currentPhase);
            OnTeamTurnStarted?.Invoke(_currentTeam);

            // 恢复所有敌方单位的行动点数
            foreach (var unit in _enemyUnits)
            {
                unit.ResetActionPoints();
                unit.ResetMovementPoints();
            }

            // 开始AI行动
            StartCoroutine(ProcessEnemyTurn());
        }

        private System.Collections.IEnumerator ProcessEnemyTurn()
        {
            foreach (var enemy in _enemyUnits)
            {
                if (enemy.IsAlive && _isBattleActive)
                {
                    _currentUnit = enemy;
                    
                    // 等待AI模块处理
                    yield return new WaitForSeconds(0.5f);
                    
                    // 检查战斗是否结束
                    if (CheckBattleEnd())
                    {
                        yield break;
                    }
                }
            }

            // 敌方回合结束，进入新回合
            EndCurrentTurn();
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

            // 应用回合结束效果
            foreach (var unit in _allUnits)
            {
                if (unit.IsAlive)
                {
                    unit.ApplyEndTurnEffects();
                }
            }

            // 检查战斗是否结束
            if (CheckBattleEnd())
            {
                return;
            }

            // 进入新回合
            StartNewTurn();
        }

        private void StartNewTurn()
        {
            _currentTurn++;
            _currentPhase = TurnPhase.StartTurn;

            OnTurnChanged?.Invoke(_currentTurn);
            OnPhaseChanged?.Invoke(_currentPhase);

            // 应用回合开始效果
            foreach (var unit in _allUnits)
            {
                if (unit.IsAlive)
                {
                    unit.ApplyStartTurnEffects();
                }
            }

            // 开始玩家回合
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

            // 没有可选单位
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
    }
}
