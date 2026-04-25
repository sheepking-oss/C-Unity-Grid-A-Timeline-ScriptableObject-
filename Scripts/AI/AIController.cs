using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Character;
using TurnBasedTactics.Grid;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.AI
{
    public class AIController : MonoBehaviour
    {
        [Header("AI配置")]
        [SerializeField] private AIType _aiType = AIType.Aggressive;
        [SerializeField] private float _aggressiveness = 0.7f;
        [SerializeField] private float _selfPreservation = 0.5f;
        [SerializeField] private float _supportPriority = 0.3f;

        private Character.Character _unit;
        private List<Character.Character> _playerUnits;
        private List<Character.Character> _allyUnits;

        public AIType AIType => _aiType;
        public Character.Character Unit => _unit;

        public void Initialize(Character.Character unit, AIType type = AIType.Aggressive)
        {
            _unit = unit;
            _aiType = type;
            
            // 根据AI类型调整参数
            switch (_aiType)
            {
                case AIType.Aggressive:
                    _aggressiveness = 0.9f;
                    _selfPreservation = 0.3f;
                    _supportPriority = 0.1f;
                    break;
                case AIType.Defensive:
                    _aggressiveness = 0.4f;
                    _selfPreservation = 0.8f;
                    _supportPriority = 0.5f;
                    break;
                case AIType.Support:
                    _aggressiveness = 0.2f;
                    _selfPreservation = 0.6f;
                    _supportPriority = 0.9f;
                    break;
                case AIType.Balanced:
                    _aggressiveness = 0.6f;
                    _selfPreservation = 0.5f;
                    _supportPriority = 0.4f;
                    break;
                case AIType.Static:
                    _aggressiveness = 0.5f;
                    _selfPreservation = 0.5f;
                    _supportPriority = 0.3f;
                    break;
            }
        }

        public void SetTargets(List<Character.Character> playerUnits, List<Character.Character> allyUnits)
        {
            _playerUnits = playerUnits;
            _allyUnits = allyUnits;
        }

        public AIAction DecideAction()
        {
            if (_unit == null || !_unit.IsAlive)
            {
                return AIAction.CreateWait();
            }

            // 获取可用的技能
            List<SkillInstance> availableSkills = _unit.GetAvailableSkills();

            // 检查是否可以攻击（不移动的情况下）
            List<Character.Character> attackableTargets = GetAttackableTargets();
            if (attackableTargets.Count > 0 && _unit.CanAct())
            {
                // 可以直接攻击
                Character.Character bestTarget = SelectBestAttackTarget(attackableTargets);
                SkillInstance bestSkill = SelectBestSkill(bestTarget, availableSkills);
                
                GridCell targetCell = GridManager.Instance.GetCell(bestTarget.GridPosition);
                return AIAction.CreateAttackOnly(targetCell, bestSkill);
            }

            // 检查是否需要移动
            if (_unit.CanMove())
            {
                // 获取可到达的位置
                List<GridCell> reachableCells = Pathfinding.Instance.GetReachableCells(
                    _unit.GridPosition, _unit.MoveRange, _unit);

                // 根据AI类型决定最佳位置
                GridCell bestPosition = SelectBestPosition(reachableCells);
                
                if (bestPosition != null)
                {
                    // 检查移动后是否可以攻击
                    List<Character.Character> targetsFromNewPos = GetTargetsFromPosition(bestPosition.Position);
                    
                    if (targetsFromNewPos.Count > 0 && _unit.CanAct())
                    {
                        Character.Character bestTarget = SelectBestAttackTarget(targetsFromNewPos);
                        SkillInstance bestSkill = SelectBestSkill(bestTarget, availableSkills);
                        
                        GridCell targetCell = GridManager.Instance.GetCell(bestTarget.GridPosition);
                        return AIAction.CreateMoveAndAttack(bestPosition, targetCell, bestSkill);
                    }

                    // 检查是否需要支持（治疗/增益）
                    if (_supportPriority > 0.5f)
                    {
                        Character.Character supportTarget = FindBestSupportTarget(bestPosition.Position);
                        if (supportTarget != null)
                        {
                            SkillInstance supportSkill = FindBestSupportSkill(supportTarget, availableSkills);
                            if (supportSkill != null)
                            {
                                GridCell targetCell = GridManager.Instance.GetCell(supportTarget.GridPosition);
                                return AIAction.CreateMoveAndSupport(bestPosition, targetCell, supportSkill);
                            }
                        }
                    }

                    // 只移动
                    return AIAction.CreateMoveOnly(bestPosition);
                }
            }

            // 检查是否可以使用支持技能（不移动的情况下）
            if (_unit.CanAct() && _supportPriority > 0.3f)
            {
                Character.Character supportTarget = FindBestSupportTarget(_unit.GridPosition);
                if (supportTarget != null)
                {
                    SkillInstance supportSkill = FindBestSupportSkill(supportTarget, availableSkills);
                    if (supportSkill != null)
                    {
                        GridCell targetCell = GridManager.Instance.GetCell(supportTarget.GridPosition);
                        return AIAction.CreateSupportOnly(targetCell, supportSkill);
                    }
                }
            }

            // 待机
            return AIAction.CreateWait();
        }

        private List<Character.Character> GetAttackableTargets()
        {
            List<Character.Character> targets = new List<Character.Character>();

            if (_playerUnits == null)
            {
                return targets;
            }

            foreach (var playerUnit in _playerUnits)
            {
                if (!playerUnit.IsAlive)
                {
                    continue;
                }

                int distance = _unit.GridPosition.ManhattanDistance(playerUnit.GridPosition);
                if (distance <= _unit.AttackRange)
                {
                    targets.Add(playerUnit);
                }
            }

            return targets;
        }

        private List<Character.Character> GetTargetsFromPosition(GridPosition position)
        {
            List<Character.Character> targets = new List<Character.Character>();

            if (_playerUnits == null)
            {
                return targets;
            }

            foreach (var playerUnit in _playerUnits)
            {
                if (!playerUnit.IsAlive)
                {
                    continue;
                }

                int distance = position.ManhattanDistance(playerUnit.GridPosition);
                if (distance <= _unit.AttackRange)
                {
                    targets.Add(playerUnit);
                }
            }

            return targets;
        }

        private Character.Character SelectBestAttackTarget(List<Character.Character> targets)
        {
            if (targets == null || targets.Count == 0)
            {
                return null;
            }

            Character.Character bestTarget = null;
            float bestScore = float.MinValue;

            foreach (var target in targets)
            {
                float score = CalculateTargetScore(target);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = target;
                }
            }

            return bestTarget;
        }

        private float CalculateTargetScore(Character.Character target)
        {
            float score = 0f;

            // 血量百分比（血量低的优先）
            float hpPercentage = (float)target.CurrentHP / target.MaxHP;
            score += (1f - hpPercentage) * 50f;

            // 距离（近的优先）
            int distance = _unit.GridPosition.ManhattanDistance(target.GridPosition);
            score -= distance * 2f;

            // 威胁等级（对我方威胁大的优先）
            float threatLevel = CalculateThreatLevel(target);
            score += threatLevel * 30f;

            // 根据AI类型调整
            if (_aiType == AIType.Aggressive)
            {
                // 激进型：优先攻击血量低的
                score *= 1.2f;
            }

            return score;
        }

        private float CalculateThreatLevel(Character.Character target)
        {
            float threat = 0f;

            // 基于攻击力
            threat += (float)target.Attack / 20f;
            threat += (float)target.MagicAttack / 20f;

            // 基于职业
            if (target.CharacterData != null)
            {
                switch (target.CharacterData.CharacterClass)
                {
                    case CharacterClass.Mage:
                        threat += 0.5f;
                        break;
                    case CharacterClass.Archer:
                        threat += 0.3f;
                        break;
                    case CharacterClass.Warrior:
                        threat += 0.2f;
                        break;
                    case CharacterClass.Healer:
                        threat += 0.4f;
                        break;
                }
            }

            return Mathf.Clamp01(threat);
        }

        private SkillInstance SelectBestSkill(Character.Character target, List<SkillInstance> skills)
        {
            if (skills == null || skills.Count == 0)
            {
                return null;
            }

            // 优先使用基本攻击
            SkillInstance bestSkill = _unit.BasicAttack;

            // 检查是否有更好的技能
            foreach (var skill in skills)
            {
                if (skill == _unit.BasicAttack)
                {
                    continue;
                }

                if (!skill.CanUse(_unit))
                {
                    continue;
                }

                // 根据技能类型选择
                SkillType skillType = skill.SkillData.SkillType;
                
                if (skillType == SkillType.Attack)
                {
                    // 攻击技能：选择伤害最高的
                    if (skill.ActualDamage > bestSkill?.ActualDamage)
                    {
                        bestSkill = skill;
                    }
                }
            }

            return bestSkill;
        }

        private GridCell SelectBestPosition(List<GridCell> positions)
        {
            if (positions == null || positions.Count == 0)
            {
                return null;
            }

            GridCell bestPosition = null;
            float bestScore = float.MinValue;

            foreach (var position in positions)
            {
                float score = CalculatePositionScore(position);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = position;
                }
            }

            return bestPosition;
        }

        private float CalculatePositionScore(GridCell position)
        {
            float score = 0f;

            // 地形加成
            score += position.GetDefenseBonus() * 2f;
            score += position.GetAvoidanceBonus() * 1.5f;

            // 与敌人的距离
            float closestEnemyDistance = float.MaxValue;
            foreach (var enemy in _playerUnits)
            {
                if (!enemy.IsAlive)
                {
                    continue;
                }
                float distance = position.Position.ManhattanDistance(enemy.GridPosition);
                if (distance < closestEnemyDistance)
                {
                    closestEnemyDistance = distance;
                }
            }

            // 根据AI类型调整距离评分
            if (_aiType == AIType.Aggressive)
            {
                // 激进型：靠近敌人
                score -= closestEnemyDistance * 3f;
            }
            else if (_aiType == AIType.Defensive)
            {
                // 防御型：保持距离
                score += closestEnemyDistance * 1f;
            }
            else
            {
                // 平衡型：在攻击范围内
                if (closestEnemyDistance <= _unit.AttackRange)
                {
                    score += 10f;
                }
            }

            // 自我保护：远离危险
            if (_selfPreservation > 0.5f)
            {
                int surroundingEnemies = 0;
                foreach (var enemy in _playerUnits)
                {
                    if (!enemy.IsAlive)
                    {
                        continue;
                    }
                    int distance = position.Position.ManhattanDistance(enemy.GridPosition);
                    if (distance <= enemy.AttackRange)
                    {
                        surroundingEnemies++;
                    }
                }
                score -= surroundingEnemies * 5f * _selfPreservation;
            }

            return score;
        }

        private Character.Character FindBestSupportTarget(GridPosition fromPosition)
        {
            if (_allyUnits == null || _allyUnits.Count == 0)
            {
                return null;
            }

            Character.Character bestTarget = null;
            float bestScore = float.MinValue;

            foreach (var ally in _allyUnits)
            {
                if (!ally.IsAlive || ally == _unit)
                {
                    continue;
                }

                float score = CalculateSupportTargetScore(ally, fromPosition);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = ally;
                }
            }

            return bestTarget;
        }

        private float CalculateSupportTargetScore(Character.Character target, GridPosition fromPosition)
        {
            float score = 0f;

            // 血量百分比（血量低的优先）
            float hpPercentage = (float)target.CurrentHP / target.MaxHP;
            score += (1f - hpPercentage) * 80f;

            // 距离
            int distance = fromPosition.ManhattanDistance(target.GridPosition);
            score -= distance * 2f;

            // 目标重要性（是否有条件）
            if (target.HasCondition(ConditionType.Poisoned)) score += 20f;
            if (target.HasCondition(ConditionType.Burned)) score += 15f;
            if (target.HasCondition(ConditionType.Stunned)) score += 30f;

            return score;
        }

        private SkillInstance FindBestSupportSkill(Character.Character target, List<SkillInstance> skills)
        {
            if (skills == null || skills.Count == 0)
            {
                return null;
            }

            SkillInstance bestSkill = null;

            foreach (var skill in skills)
            {
                if (!skill.CanUse(_unit))
                {
                    continue;
                }

                SkillType skillType = skill.SkillData.SkillType;
                
                if (skillType == SkillType.Healing)
                {
                    // 治疗技能：选择治疗量最高的
                    if (bestSkill == null || skill.ActualHealing > bestSkill.ActualHealing)
                    {
                        bestSkill = skill;
                    }
                }
                else if (skillType == SkillType.Buff)
                {
                    // 增益技能
                    if (bestSkill == null)
                    {
                        bestSkill = skill;
                    }
                }
            }

            return bestSkill;
        }
    }
}
