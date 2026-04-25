using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Skills;
using System.Collections.Generic;

namespace TurnBasedTactics.Character
{
    public class Healer : Character
    {
        [Header("治疗者特性")]
        [SerializeField] private int _healingBonusPerLevel = 5;
        [SerializeField] private int _mpCostReduction = 0;
        [SerializeField] private float _healingPowerMultiplier = 1.0f;

        public override void Initialize(CharacterDataSO data, Team team, GridPosition position)
        {
            base.Initialize(data, team, position);
            
            // 治疗者的特殊初始化
            if (data != null && data.CharacterClass == CharacterClass.Healer)
            {
                // 治疗者有更高的魔法值和魔法防御
                _currentStats.MaxMP = Mathf.FloorToInt(_currentStats.MaxMP * 1.3f);
                _currentStats.MagicDefense = Mathf.FloorToInt(_currentStats.MagicDefense * 1.2f);
                _currentStats.CurrentMP = _currentStats.MaxMP;
            }
        }

        public override void ApplyStartTurnEffects()
        {
            base.ApplyStartTurnEffects();
            
            // 治疗者的被动：每回合恢复少量魔法值
            if (IsAlive)
            {
                ApplyMPRestore(3);
            }
        }

        public void UseHeal()
        {
            // 治疗：单体治疗
            Debug.Log($"{gameObject.name} used Heal!");
        }

        public void UseGroupHeal()
        {
            // 群体治疗：治疗所有友方单位
            Debug.Log($"{gameObject.name} used Group Heal!");
        }

        public void UseRevive()
        {
            // 复活：复活一名倒下的友方单位
            Debug.Log($"{gameObject.name} used Revive!");
        }

        public void UseProtect()
        {
            // 保护：给友方单位添加护盾
            Debug.Log($"{gameObject.name} used Protect!");
        }

        public void UseInspire()
        {
            // 鼓舞：提升友方单位的攻击力
            Debug.Log($"{gameObject.name} used Inspire!");
        }

        public int CalculateHealingAmount(int baseHealing)
        {
            int totalHealing = Mathf.FloorToInt(baseHealing * _healingPowerMultiplier);
            totalHealing += _healingBonusPerLevel * (_currentLevel - 1);
            return totalHealing;
        }

        public int ReduceMPCost(int baseCost)
        {
            return Mathf.Max(0, baseCost - _mpCostReduction);
        }

        protected override void LevelUp()
        {
            base.LevelUp();
            
            // 治疗者升级时获得额外的治疗加成
            _healingBonusPerLevel += 1;
        }
    }
}
