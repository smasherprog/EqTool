namespace EQToolShared.Enums
{
    public enum BuildType
    {
        Release,
        Debug,
        Test,
        Beta,
        Quarm
    }
    // pigparse only reports errors now. The other values are what older versions sent, and what older rows have.
    public enum EventType
    {
        Error,
        StartUp,
        Update,
        OpenMap,
        OpenMobInfo,
        OpenDPS,
        OpenTriggers
    }
}
