namespace CarMatch.Core
{
    public enum CellType
    {
        Empty,
        Car,
        Wall,
        Crate,
        Tunnel,
        ColorGate
    }

    public enum GameStatus
    {
        Playing,
        Won,
        LostTrayFull,
        LostDeadlock
    }
}
