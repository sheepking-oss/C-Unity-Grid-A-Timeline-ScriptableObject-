namespace TurnBasedTactics.Combat
{
    public enum RangeShape
    {
        Diamond,        // 菱形（曼哈顿距离）- 标准战棋范围
        Square,         // 正方形（切比雪夫距离）
        Circle,         // 圆形（欧几里得距离）
        Cross,          // 十字形
        XShape          // X形（对角线）
    }

    public enum LineShape
    {
        Straight,       // 正方向直线（上下左右）
        Diagonal,       // 对角线直线
        AnyDirection,   // 任意方向（Bresenham）
        Wide            // 宽直线（类似横排）
    }

    public enum AreaEffectShape
    {
        Diamond,        // 菱形范围
        Square,         // 正方形范围
        Circle,         // 圆形范围
        Cross,          // 十字形
        Line,           // 直线形（从施法者到目标）
        SelfOnly,       // 仅自身
        AllAllies,      // 所有友方
        AllEnemies      // 所有敌方
    }
}
