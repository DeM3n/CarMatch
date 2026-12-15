namespace CarMatch.Core
{
    public enum CellType
    {
        Empty,
        Car,
        Wall,
        Crate,
        Tunnel
    }

    public enum GameStatus
    {
        Playing,
        Won,
        LostTrayFull,
        LostDeadlock
    }
}
