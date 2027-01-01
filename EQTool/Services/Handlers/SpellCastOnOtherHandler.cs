using EQTool.Models;
using System.Linq;

namespace EQTool.Services.Handlers
{
    public class SpellCastOnOtherHandler : BaseHandler
    {
        private readonly SpellHandlerService baseSpellYouCastingHandler;
        private readonly SpellDurations spellDurations;

        public SpellCastOnOtherHandler(
            SpellDurations spellDurations,
            SpellHandlerService baseSpellYouCastingHandler, BaseHandlerData baseHandlerData) : base(baseHandlerData)
        {
            this.spellDurations = spellDurations;
            this.baseSpellYouCastingHandler = baseSpellYouCastingHandler;
            logEvents.SpellCastOnOtherEvent += LogEvents_SpellCastOnOtherEvent;
        }

        private void LogEvents_SpellCastOnOtherEvent(object sender, SpellCastOnOtherEvent e)
        {
            var userCastingSpell = activePlayer.UserCastingSpell;
            var userCastSpellDateTime = activePlayer.UserCastSpellDateTime;
            if (userCastingSpell != null && userCastSpellDateTime != null)
            {
                var dt = e.TimeStamp - userCastSpellDateTime.Value;
                if (dt.TotalMilliseconds >= (userCastingSpell.casttime - 600) && e.Spells.Any(a => a.name == userCastingSpell.name))
                {
                    appDispatcher.DispatchUI(() =>
                    {
                        activePlayer.UserCastingSpell = null;
                        activePlayer.UserCastSpellDateTime = null;
                    });
                    var target = e.TargetName;
                    if (string.Equals(userCastingSpell.name, "Theft of Thought", System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(userCastingSpell.name, "dictate", System.StringComparison.OrdinalIgnoreCase)
                        )
                    {
                        target = EQSpells.SpaceYou;
                    }
                    baseSpellYouCastingHandler.Handle(userCastingSpell, target, 0, e.TimeStamp, e.IsTest);
                    return;
                }
                else
                {
                    userCastingSpell = null;
                    userCastSpellDateTime = null;
                }
            }

            if (userCastingSpell == null)
            {
                userCastingSpell = spellDurations.MatchClosestLevelToSpell(e.Spells, e.TimeStamp);
            }

            baseSpellYouCastingHandler.Handle(userCastingSpell, e.TargetName, 0, e.TimeStamp, e.IsTest);
        }
    }
}
