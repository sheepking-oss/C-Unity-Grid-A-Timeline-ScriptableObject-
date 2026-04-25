namespace TurnBasedTactics.AI
{
    public enum AIType
    {
        Aggressive,     // 激进型：优先攻击最近的敌人
        Defensive,      // 防御型：优先保护友方
        Support,        // 辅助型：优先治疗和增益
        Balanced,       // 平衡型：根据情况决定
        Static          // 静止型：不移动，只攻击范围内敌人
    }

    public enum AIActionType
    {
        MoveAndAttack,
        MoveAndSupport,
        AttackOnly,
        SupportOnly,
        MoveOnly,
        Wait
    }

    public struct AIAction
    {
        public AIActionType ActionType;
        public Grid.GridCell TargetPosition;
        public Grid.GridCell AttackTarget;
        public Skills.SkillInstance SelectedSkill;

        public static AIAction CreateMoveAndAttack(Grid.GridCell targetPos, Grid.GridCell attackTarget, Skills.SkillInstance skill = null)
        {
            return new AIAction
            {
                ActionType = AIActionType.MoveAndAttack,
                TargetPosition = targetPos,
                AttackTarget = attackTarget,
                SelectedSkill = skill
            };
        }

        public static AIAction CreateMoveAndSupport(Grid.GridCell targetPos, Grid.GridCell supportTarget, Skills.SkillInstance skill)
        {
            return new AIAction
            {
                ActionType = AIActionType.MoveAndSupport,
                TargetPosition = targetPos,
                AttackTarget = supportTarget,
                SelectedSkill = skill
            };
        }

        public static AIAction CreateAttackOnly(Grid.GridCell target, Skills.SkillInstance skill = null)
        {
            return new AIAction
            {
                ActionType = AIActionType.AttackOnly,
                AttackTarget = target,
                SelectedSkill = skill
            };
        }

        public static AIAction CreateSupportOnly(Grid.GridCell target, Skills.SkillInstance skill)
        {
            return new AIAction
            {
                ActionType = AIActionType.SupportOnly,
                AttackTarget = target,
                SelectedSkill = skill
            };
        }

        public static AIAction CreateMoveOnly(Grid.GridCell targetPos)
        {
            return new AIAction
            {
                ActionType = AIActionType.MoveOnly,
                TargetPosition = targetPos
            };
        }

        public static AIAction CreateWait()
        {
            return new AIAction
            {
                ActionType = AIActionType.Wait
            };
        }
    }
}
