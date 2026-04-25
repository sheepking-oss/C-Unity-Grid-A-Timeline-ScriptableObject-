namespace TurnBasedTactics.TurnSystem
{
    public enum TurnPhase
    {
        StartTurn,      // 回合开始
        PlayerTurn,     // 玩家回合
        EnemyTurn,      // 敌方回合
        EndTurn,        // 回合结束
        Victory,        // 胜利
        Defeat          // 失败
    }

    public enum ActionState
    {
        NotStarted,     // 未开始
        InProgress,     // 进行中
        Completed,      // 已完成
        Cancelled       // 已取消
    }
}
