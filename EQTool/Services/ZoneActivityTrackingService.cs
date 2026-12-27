using EQTool.Models;
using EQTool.ViewModels;
using EQToolShared;
using EQToolShared.APIModels.ZoneControllerModels;
using EQToolShared.Enums;
using System;
using System.Diagnostics;
using System.Windows.Media.Media3D;

namespace EQTool.Services
{
    public class ZoneActivityTrackingService
    {
        private readonly LogEvents logParser;
        private readonly PigParseApi pigParseApi;
        private readonly ActivePlayer activePlayer;
        private readonly LoggingService loggingService;
        private Point3D? LastLocation = null;
        private DateTime LastKaelFactionEngagedSend = DateTime.UtcNow.AddMonths(-2);

        public ZoneActivityTrackingService(LogEvents logParser, ActivePlayer activePlayer, PigParseApi pigParseApi, LoggingService loggingService)
        {
            this.logParser = logParser;
            this.logParser.SlainEvent += LogParser_DeathEvent;
            this.logParser.ConEvent += LogParser_ConEvent;
            this.logParser.PlayerLocationEvent += LogParser_PlayerLocationEvent;
            this.logParser.DamageEvent += LogParser_DamageEvent;
            this.logParser.SpellCastOnOtherEvent += LogParser_SpellCastOnOtherEvent;
            this.pigParseApi = pigParseApi;
            this.activePlayer = activePlayer;
            this.loggingService = loggingService;
        }

        private void LogParser_ConEvent(object sender, ConEvent e)
        {
            if (activePlayer.Player?.Server == null || e.IsTest)
            {
                return;
            }

            try
            {
                Debug.WriteLine($"Zone activity seen: {e.Name}");
                pigParseApi.SendNPCActivity(new NPCActivityRequest
                {
                    NPCData = new NPCData
                    {
                        LocX = LastLocation.HasValue ? LastLocation.Value.X : (double?)null,
                        LocY = LastLocation.HasValue ? LastLocation.Value.Y : (double?)null,
                        Zone = activePlayer.Player.Zone,
                        Name = e.Name
                    },
                    Server = activePlayer.Player.Server.Value,
                    IsDeath = false
                });
            }
            catch (Exception ex)
            {
                loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
            }
        }

        private void LogParser_PlayerLocationEvent(object sender, PlayerLocationEvent e)
        {
            if (!e.IsTest)
            {
                LastLocation = e.Location;
            }
        }

        private void LogParser_DeathEvent(object sender, SlainEvent e)
        {
            if (activePlayer.Player?.Server == null || e.IsTest)
            {
                return;
            }

            try
            {
                Debug.WriteLine($"Zone activity death: {e.Victim}");
                pigParseApi.SendNPCActivity(new NPCActivityRequest
                {
                    NPCData = new NPCData
                    {
                        LocX = LastLocation.HasValue ? LastLocation.Value.X : (double?)null,
                        LocY = LastLocation.HasValue ? LastLocation.Value.Y : (double?)null,
                        Zone = activePlayer.Player.Zone,
                        Name = e.Victim
                    },
                    Server = activePlayer.Player.Server.Value,
                    IsDeath = true
                });
            }
            catch (Exception ex)
            {
                loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
            }
        }

        private void LogParser_DamageEvent(object sender, DamageEvent e)
        {
            if (activePlayer.Player?.Server == null || e.IsTest || !Zones.KaelFactionMobs.Contains(e.TargetName))
            {
                return;
            }
            if ((DateTime.UtcNow - LastKaelFactionEngagedSend).TotalSeconds < 15)
            {
                return;
            }
            LastKaelFactionEngagedSend = DateTime.UtcNow;
            try
            {
                pigParseApi.SendNPCActivity(new NPCActivityRequest
                {
                    NPCData = new NPCData
                    {
                        LocX = LastLocation.HasValue ? LastLocation.Value.X : (double?)null,
                        LocY = LastLocation.HasValue ? LastLocation.Value.Y : (double?)null,
                        Zone = activePlayer.Player.Zone,
                        Name = e.TargetName
                    },
                    Server = activePlayer.Player.Server.Value,
                    IsDeath = false,
                    IsEngaged = true
                });
            }
            catch (Exception ex)
            {
                loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
            }
        }

        private void LogParser_SpellCastOnOtherEvent(object sender, SpellCastOnOtherEvent e)
        {
            if (activePlayer.Player?.Server == null || e.IsTest || !Zones.KaelFactionMobs.Contains(e.TargetName))
            {
                return;
            }
            if ((DateTime.UtcNow - LastKaelFactionEngagedSend).TotalSeconds < 15)
            {
                return;
            }
            LastKaelFactionEngagedSend = DateTime.UtcNow;
            try
            {
                pigParseApi.SendNPCActivity(new NPCActivityRequest
                {
                    NPCData = new NPCData
                    {
                        LocX = LastLocation.HasValue ? LastLocation.Value.X : (double?)null,
                        LocY = LastLocation.HasValue ? LastLocation.Value.Y : (double?)null,
                        Zone = activePlayer.Player.Zone,
                        Name = e.TargetName
                    },
                    Server = activePlayer.Player.Server.Value,
                    IsDeath = false,
                    IsEngaged = true
                });
            }
            catch (Exception ex)
            {
                loggingService.Log(ex.ToString(), EventType.Error, activePlayer?.Player?.Server);
            }
        }
    }
}
