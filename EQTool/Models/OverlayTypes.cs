namespace EQTool.Models
{
    public enum OverlayTypes
    {
        // these three are unused, but settings files store the values by number, so they keep their places
        FTEEvent,
        FTETimerEvent,
        RootBreakEvent,
        RandomRollEvent,
        DeathLoopEvent,
        AfkAttackedEvent,
        InOutCallsEvent,
        MaxTypes
    }
}
