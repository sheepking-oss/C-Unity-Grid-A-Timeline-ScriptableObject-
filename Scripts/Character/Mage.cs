using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.Character
{
    public class Mage : Character
    {
        [Header("法师特性")]
        [SerializeField] private int _magicAttackBonusPerLevel = 3;
        [SerializeField] private int _mpRegenPerTurn = 5;
        [SerializeField] private float _spellPowerMultiplier = 1.0f;

        public override void Initialize(CharacterDataSO data, Team team, GridPosition position)
        {
            base.Initialize(data, team, position);
            
            // 法师的特殊初始化
            if (data != null && data.CharacterClass == CharacterClass.Mage)
            {
                // 法师有更高的魔法值和魔法攻击力
                _currentStats.MaxMP = Mathf.FloorToInt(_currentStats.MaxMP * 1.5f);
                _currentStats.MagicAttack = Mathf.FloorToInt(_currentStats.MagicAttack * 1.4f);
                _currentStats.CurrentMP = _currentStats.MaxMP;
            }
        }

        public override void ApplyStartTurnEffects()
        {
            base.ApplyStartTurnEffects();
            
            // 法师的被动：每回合恢复魔法值
            if (IsAlive)
            {
                ApplyMPRestore(_mpRegenPerTurn);
            }
        }

        public void UseFireball()
        {
            // 火球术：高伤害单体魔法
            Debug.Log($"{gameObject.name} used Fireball!");
        }

        public void UseIceBlast()
        {
            // 冰霜冲击：伤害并减速
            Debug.Log($"{gameObject.name} used Ice Blast!");
        }

        public void UseThunderstorm()
        {
            // 雷暴：范围魔法攻击
            Debug.Log($"{gameObject.name} used Thunderstorm!");
        }

        public void UseTeleport()
        {
            // 传送：短距离移动
            Debug.Log($"{gameObject.name} used Teleport!");
        }

        public int CalculateSpellDamage(int baseDamage)
        {
            return Mathf.FloorToInt(baseDamage * _spellPowerMultiplier);
        }

        protected override void LevelUp()
        {
            base.LevelUp();
            
            // 法师升级时获得额外的魔法攻击加成
            _currentStats.MagicAttack += _magicAttackBonusPerLevel;
        }
    }
}
