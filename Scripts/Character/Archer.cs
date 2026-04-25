using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.Character
{
    public class Archer : Character
    {
        [Header("弓手特性")]
        [SerializeField] private int _criticalChanceBonus = 15;
        [SerializeField] private int _rangeBonusPerLevel = 0;
        [SerializeField] private bool _canMoveAfterAttack = false;

        public override void Initialize(CharacterDataSO data, Team team, GridPosition position)
        {
            base.Initialize(data, team, position);
            
            // 弓手的特殊初始化
            if (data != null && data.CharacterClass == CharacterClass.Archer)
            {
                // 弓手有更远的攻击范围
                _currentStats.AttackRange = Mathf.Max(3, _currentStats.AttackRange);
                _currentStats.Speed = Mathf.FloorToInt(_currentStats.Speed * 1.2f);
            }
        }

        public override void ApplyStartTurnEffects()
        {
            base.ApplyStartTurnEffects();
            
            // 弓手的被动：每回合有几率获得先攻
            if (IsAlive && Random.value < 0.3f)
            {
                AddCondition(ConditionType.Hasted, 1);
                Debug.Log($"{gameObject.name} gained Haste from passive!");
            }
        }

        public bool CanPerformCriticalHit()
        {
            // 弓手有更高的暴击几率
            int baseCriticalChance = 10;
            int totalChance = baseCriticalChance + _criticalChanceBonus;
            return Random.Range(0, 100) < totalChance;
        }

        public void UsePiercingShot()
        {
            // 穿刺射击：穿透直线上的敌人
            Debug.Log($"{gameObject.name} used Piercing Shot!");
        }

        public void UseRainOfArrows()
        {
            // 箭雨：范围攻击
            Debug.Log($"{gameObject.name} used Rain of Arrows!");
        }

        protected override void LevelUp()
        {
            base.LevelUp();
            
            // 弓手升级时获得暴击几率加成
            _criticalChanceBonus += 2;
        }
    }
}
