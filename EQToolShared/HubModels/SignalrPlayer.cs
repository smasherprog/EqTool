using EQToolShared.HubModels;

namespace EQToolShared.Map
{
    public enum MapLocationSharing
    {
        Everyone,
        GuildOnly
    }

    public class SignalrPlayerV2: BaseSignalRModel
    {
        public string Name { get; set; } 
        public double? TrackingDistance { get; set; }
    }
}