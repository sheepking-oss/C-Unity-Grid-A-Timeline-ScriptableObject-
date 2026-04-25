using System;

namespace TurnBasedTactics.DataStructures
{
    [Serializable]
    public struct CharacterStats
    {
        public int MaxHP;          // 最大生命值
        public int CurrentHP;      // 当前生命值
        public int MaxMP;          // 最大魔法值
        public int CurrentMP;      // 当前魔法值
        public int Attack;         // 攻击力
        public int Defense;        // 防御力
        public int MagicAttack;    // 魔法攻击力
        public int MagicDefense;   // 魔法防御力
        public int Speed;          // 速度（影响行动顺序）
        public int MoveRange;      // 移动范围
        public int AttackRange;    // 攻击范围

        public static CharacterStats operator +(CharacterStats a, CharacterStats b)
        {
            return new CharacterStats
            {
                MaxHP = a.MaxHP + b.MaxHP,
                CurrentHP = a.CurrentHP + b.CurrentHP,
                MaxMP = a.MaxMP + b.MaxMP,
                CurrentMP = a.CurrentMP + b.CurrentMP,
                Attack = a.Attack + b.Attack,
                Defense = a.Defense + b.Defense,
                MagicAttack = a.MagicAttack + b.MagicAttack,
                MagicDefense = a.MagicDefense + b.MagicDefense,
                Speed = a.Speed + b.Speed,
                MoveRange = a.MoveRange + b.MoveRange,
                AttackRange = a.AttackRange + b.AttackRange
            };
        }

        public static CharacterStats operator -(CharacterStats a, CharacterStats b)
        {
            return new CharacterStats
            {
                MaxHP = Math.Max(0, a.MaxHP - b.MaxHP),
                CurrentHP = Math.Max(0, a.CurrentHP - b.CurrentHP),
                MaxMP = Math.Max(0, a.MaxMP - b.MaxMP),
                CurrentMP = Math.Max(0, a.CurrentMP - b.CurrentMP),
                Attack = Math.Max(0, a.Attack - b.Attack),
                Defense = Math.Max(0, a.Defense - b.Defense),
                MagicAttack = Math.Max(0, a.MagicAttack - b.MagicAttack),
                MagicDefense = Math.Max(0, a.MagicDefense - b.MagicDefense),
                Speed = Math.Max(0, a.Speed - b.Speed),
                MoveRange = Math.Max(0, a.MoveRange - b.MoveRange),
                AttackRange = Math.Max(0, a.AttackRange - b.AttackRange)
            };
        }

        public static CharacterStats operator *(CharacterStats a, float multiplier)
        {
            return new CharacterStats
            {
                MaxHP = (int)(a.MaxHP * multiplier),
                CurrentHP = (int)(a.CurrentHP * multiplier),
                MaxMP = (int)(a.MaxMP * multiplier),
                CurrentMP = (int)(a.CurrentMP * multiplier),
                Attack = (int)(a.Attack * multiplier),
                Defense = (int)(a.Defense * multiplier),
                MagicAttack = (int)(a.MagicAttack * multiplier),
                MagicDefense = (int)(a.MagicDefense * multiplier),
                Speed = (int)(a.Speed * multiplier),
                MoveRange = (int)(a.MoveRange * multiplier),
                AttackRange = (int)(a.AttackRange * multiplier)
            };
        }
    }
}
