using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.Character
{
    public class Warrior : Character
    {
        [Header("战士特性")]
        [SerializeField] private int _defenseBonusPerLevel = 2;
        [SerializeField] private int _tauntCooldown = 3;
        [SerializeField] private int _currentTauntCooldown = 0;

        public override void Initialize(CharacterDataSO data, Team team, GridPosition position)
        {
            base.Initialize(data, team, position);
            
            // 战士的特殊初始化
            if (data != null && data.CharacterClass == CharacterClass.Warrior)
            {
                // 战士有更高的生命值和防御
                _currentStats.MaxHP = Mathf.FloorToInt(_currentStats.MaxHP * 1.2f);
                _currentStats.Defense = Mathf.FloorToInt(_currentStats.Defense * 1.3f);
                _currentStats.CurrentHP = _currentStats.MaxHP;
            }
        }

        public override void ApplyStartTurnEffects()
        {
            base.ApplyStartTurnEffects();
            
            // 减少技能冷却
            if (_currentTauntCooldown > 0)
            {
                _currentTauntCooldown--;
            }
            
            // 战士的被动：每回合恢复少量生命值
            if (IsAlive)
            {
                int hpRegen = Mathf.FloorToInt(MaxHP * 0.05f);
                ApplyHealing(hpRegen);
            }
        }

        public void UseTaunt()
        {
            if (_currentTauntCooldown > 0)
            {
                Debug.Log("Taunt is on cooldown!");
                return;
            }
            
            // 嘲讽效果：让周围敌人优先攻击自己
            AddCondition(ConditionType.Protected, 2);
            _currentTauntCooldown = _tauntCooldown;
            
            Debug.Log($"{gameObject.name} used Taunt!");
        }

        protected override void LevelUp()
        {
            base.LevelUp();
            
            // 战士升级时获得额外的防御加成
            _currentStats.Defense += _defenseBonusPerLevel;
        }
    }
}
