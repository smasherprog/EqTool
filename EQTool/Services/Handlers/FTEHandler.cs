using EQTool.Models;
using System.Windows.Media;

namespace EQTool.Services.Handlers
{
    // Announces "<player> <Guild> FTE <npc>" (overlay text and/or TTS, per the player's FTE settings).
    // The guild comes straight from the log line, so there is no pigparse API lookup.
    // The FTE %-rule countdown timers (96%/97%/Lodizal) that used to live here are now built-in
    // triggers - see BuiltInTriggers.CreateFTE97Rule and friends.
    public class FTEHandler : BaseHandler
    {
        public FTEHandler(BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            logEvents.FTEEvent += LogParser_FTEEvent;
        }

        private void LogParser_FTEEvent(object sender, FTEEvent e)
        {
            if (activePlayer?.Player?.FTEAudio == true)
            {
                textToSpeach.Say($"{e.FTEPerson} F T E {e.NPCName}");
            }
            var doAlert = activePlayer?.Player?.FTEOverlay ?? false;
            if (doAlert)
            {
                var text = string.IsNullOrWhiteSpace(e.GuildName)
                    ? $"{e.FTEPerson} FTE {e.NPCName}"
                    : $"{e.FTEPerson} <{e.GuildName}> FTE {e.NPCName}";
                logEvents.Handle(new OverlayEvent { Text = text, ForeGround = Brushes.Yellow, Duration = System.TimeSpan.FromSeconds(3) });
            }
        }
    }
}
