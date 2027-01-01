using EQToolShared;
using EQToolShared.Enums;
using EQToolShared.HubModels;
using EQToolShared.Map;
using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace EQTool.Models
{
    public class BaseLogParseEvent
    {
        public DateTime TimeStamp { get; set; }
        public string Line { get; set; }
        public int LineCounter { get; set; }
        // True when the line came from one of the settings window's Test buttons. It never happened in
        // the game, so don't tell the server or other players about it, or remember it to tell them
        // later. Required, so that no parser can forget to pass it on.
        public required bool IsTest { get; set; }
    }

    public class ExpGainedEvent : BaseLogParseEvent
    {
    }

    public enum FactionStatus
    {
        GotBetter,
        GotWorse,
        CouldNotGetBetter,
        CouldNotGetWorse
    }

    public class FactionEvent : BaseLogParseEvent
    {
        public string Faction { get; set; }
        public FactionStatus FactionStatus { get; set; }
    }

    public class PlayerLocationEvent : BaseLogParseEvent
    {
        public Point3D Location { get; set; }
        public PlayerInfo PlayerInfo { get; set; }
    }
    public class WhoEvent : BaseLogParseEvent { }
    public class CampEvent : BaseLogParseEvent { }
    public class QuakeEvent : BaseLogParseEvent { }
    public class BoatEvent : BaseLogParseEvent
    {
        public Boats Boat { get; set; }
        public string StartPoint { get; set; }
    }
    public class RingWarEvent : BaseLogParseEvent
    {
    }
    public class DamageEvent : BaseLogParseEvent
    {
        public string TargetName { get; set; }
        public string AttackerName { get; set; }
        public int DamageDone { get; set; }
        public string DamageType { get; set; }

        public int? LevelGuess { get; set; }
    }

    public class ConEvent : BaseLogParseEvent
    {
        public string Name { get; set; }
    }

    public class SlainEvent : BaseLogParseEvent
    {
        public string Victim { get; set; }

        public string Killer { get; set; }
    }

    public class ConfirmedDeathEvent : BaseLogParseEvent
    {
        public string Victim { get; set; }

        public string Killer { get; set; }
    }

    public class YouResurrectedEvent : BaseLogParseEvent
    {
    }

    // Raised to send a tombstone to the other EQTool users in its zone, or, with Removed, to clear it from their maps.
    public class TombstoneShareEvent
    {
        public SignalrTombstone Tombstone { get; set; }
        public bool Removed { get; set; }
    }

    public class TombstoneReceivedRemoteEvent
    {
        public SignalrTombstone Tombstone { get; set; }
        public bool Removed { get; set; }
    }

    public class WhoPlayerEvent : BaseLogParseEvent
    {
        public EQToolShared.APIModels.PlayerControllerModels.Player PlayerInfo { get; set; }
    }

    public class CommsEvent : BaseLogParseEvent
    {
        public enum Channel
        {
            NONE = 0b_0000_0000,
            TELL = 0b_0000_0001,
            SAY = 0b_0000_0010,
            GROUP = 0b_0000_0100,
            GUILD = 0b_0000_1000,
            AUCTION = 0b_0001_0000,
            OOC = 0b_0010_0000,
            SHOUT = 0b_0100_0000,
            RAID = 0b_1000_0000,
            CHANNEL = 0b_1_0000_0000,
            ANY = TELL | SAY | GROUP | GUILD | AUCTION | OOC | SHOUT | RAID | CHANNEL
        }

        public CommsEvent.Channel TheChannel { get; set; }
        public string Content { get; set; }
        public string Receiver { get; set; }
        public string Sender { get; set; }
    }

    public class DisciplineCooldownEvent : BaseLogParseEvent
    {
        public int TotalTimerSeconds { get; set; }
        // empty when the message doesn't say which discipline ("You can use a new discipline in ...")
        public string DisciplineName { get; set; }
    }

    public class PetEvent : BaseLogParseEvent
    {
        public enum PetIncident
        {
            NONE,
            LEADER,
            RECLAIMED,
            DEATH,
            CREATION,
            GETLOST,
            PETATTACK,
            PETLIFETAP,
            PETFOLLOWME,
            SITSTAND,
            GUARD,
            ANY,
        }

        public string PetName { get; set; }
        public string LeaderName { get; set; }
        public PetEvent.PetIncident Incident { get; set; }

    }

    public class LoadingPleaseWaitEvent : BaseLogParseEvent
    {
    }

    public class WelcomeEvent : BaseLogParseEvent
    {
    }

    public class GroupLeaderEvent : BaseLogParseEvent
    {
        public string GroupLeaderName { get; set; } = string.Empty;
    }

    public class YouBeginCastingEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
    }

    public class YouFinishCastingEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
        public string TargetName { get; set; }
    }

    public class SpellCastOnYouEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
    }

    public class SpellCastOnOtherEvent : BaseLogParseEvent
    {
        public List<Spell> Spells { get; set; }
        public string TargetName { get; set; }
    }

    // Raised by SpellHandlerService once a landing on the player has been resolved to one spell
    // (after cast-time matching and disambiguation).
    // Duration is the one the spell window uses, or zero for spells tracked as counts.
    public class SpellLandedEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public class ResistSpellEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
        public bool isYou { get; set; }
    }

    public class AfterPlayerChangedEvent : BaseLogParseEvent
    {
    }
    //this event will be called BEFORE the player data is swapped out. Subscribe to this event if you need to do things before the player data is changed.
    //If there is no previous player, then this will not be called.
    public class BeforePlayerChangedEvent : BaseLogParseEvent
    {
    }


    public class ClassDetectedEvent : BaseLogParseEvent
    {
        public PlayerClasses PlayerClass { get; set; }
    }
    public class PlayerLevelDetectionEvent : BaseLogParseEvent
    {
        public int PlayerLevel { get; set; }
    }

    public class RandomRollEvent : BaseLogParseEvent
    {
        public string PlayerName { get; set; }
        public int MaxRoll { get; set; }
        public int Roll { get; set; }
    }

    public class CompleteHealEvent : BaseLogParseEvent
    {
        public string Recipient { get; set; }
        public string Tag { get; set; }
        public string Position { get; set; }
        public string Caster { get; set; }
    }

    public class YouHaveFinishedMemorizingEvent : BaseLogParseEvent
    {
        public string SpellName { get; set; }
    }

    public class YouForgetEvent : BaseLogParseEvent
    {
        public string SpellName { get; set; }
    }

    public class YourSpellInterruptedEvent : BaseLogParseEvent
    {
    }

    public class DragonRoarEvent : BaseLogParseEvent
    {
        public Spell Spell { get; set; }
    }
    public class BaseRemoteEvent
    {
        public Point3D? Location { get; set; }
    }

    public class DragonRoarRemoteEvent : BaseRemoteEvent
    {
        public string SpellName { get; set; }
    }

    public class PlayerDisconnectReceivedRemoteEvent
    {
        public SignalrPlayerV2 Player { get; set; }
    }
    public class OtherPlayerLocationReceivedRemoteEvent
    {
        public SignalrPlayerV2 Player { get; set; }
    }

    public class SpellWornOffSelfEvent : BaseLogParseEvent
    {
        public List<string> SpellNames { get; set; }
    }
    public class SpellWornOffOtherEvent : BaseLogParseEvent
    {
        public string SpellName { get; set; }
    }
    public class YourItemBeginsToGlow : BaseLogParseEvent
    {
        public string ItemName { get; set; }
    }

    public class YouZonedEvent : BaseLogParseEvent
    {
        public string LongName { get; set; }
        public string ShortName { get; set; }
    }
    public class MendWoundsEvent : BaseLogParseEvent
    {
    }

    public class LineEvent : BaseLogParseEvent
    {
    }

    public class OverlayEvent
    {
        public string Text { get; set; }
        public System.Windows.Media.Brush ForeGround { get; set; }
        public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(5);
        // Optional text size; falls back to the overlay default when null.
        public double? FontSize { get; set; }
    }

    // The in/out banner: one line that stays up and changes in place. Null text takes it down.
    public class InOutBannerEvent
    {
        public string Text { get; set; }
        public string Detail { get; set; }
        public System.Windows.Media.Brush ForeGround { get; set; }
    }

    public class TimerBarEvent
    {
        public string Name { get; set; }
        public int TotalSeconds { get; set; }
        // Optional progress-bar color; falls back to the overlay default when null.
        public System.Windows.Media.Brush BarColor { get; set; }
    }
}
