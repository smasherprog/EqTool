using EQToolShared.Enums;

namespace EQToolApis.Models
{
    // The servers pigparse.org shows on its landing page and relays through its hub. Red and Quarm
    // are no longer served there; their Servers values stay so stored data and old settings still
    // read. The pigparse client still tracks Red characters for its own local features.
    public static class SupportedServers
    {
        public static bool IsSupported(Servers server)
        {
            return server == Servers.Green || server == Servers.Blue;
        }
    }
}
