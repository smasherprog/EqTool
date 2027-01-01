using EQTool.Models;
using EQTool.ViewModels;
using System;

namespace EQTool.Services
{
    public class SettingsTestRunOverlay
    {
        private readonly ActivePlayer activePlayer;
        private readonly LogParser logParser;
        private readonly Action[] actions = new Action[(int)OverlayTypes.MaxTypes];

        public SettingsTestRunOverlay(ActivePlayer activePlayer, LogParser logParser)
        {
            this.activePlayer = activePlayer;
            this.logParser = logParser;
            actions[(int)OverlayTypes.RandomRollEvent] = RandomRollEvent;
            actions[(int)OverlayTypes.DeathLoopEvent] = DeathLoopEvent;
            actions[(int)OverlayTypes.AfkAttackedEvent] = AfkAttackedEvent;
            actions[(int)OverlayTypes.InOutCallsEvent] = InOutCallsEvent;
        }

        public void RunTest(OverlayTypes overlayType)
        {
            if (activePlayer?.Player == null)
            {
                return;
            }
            ((App)System.Windows.Application.Current).OpenOverLayWindow();
            actions[(int)overlayType]?.Invoke();
        }

        private void PushTest(string line)
        {
            logParser.Push(line, DateTime.Now, isTest: true);
        }

        private void RandomRollEvent()
        {
            var random = new Random();
            var randomgroup = random.Next(100, 1000);
            var r = random.Next(0, randomgroup);

            PushTest("**A Magic Die is rolled by Whitewitch.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            r = random.Next(0, randomgroup);
            PushTest("**A Magic Die is rolled by Huntor.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            r = random.Next(0, randomgroup);
            PushTest("**A Magic Die is rolled by Vasanle.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            r = random.Next(0, randomgroup);
            PushTest("**A Magic Die is rolled by Sanare.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            r = random.Next(0, randomgroup);
            PushTest("**A Magic Die is rolled by Sanare.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            r = random.Next(0, randomgroup);
            PushTest("**A Magic Die is rolled by Stigeon.");
            PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            var playername = activePlayer?.Player?.Name;
            if (!string.IsNullOrWhiteSpace(playername))
            {
                r = random.Next(0, randomgroup);
                PushTest($"**A Magic Die is rolled by {playername}.");
                PushTest($"**It could have been any number from 0 to {randomgroup}, but this time it turned up a {r}.");
            }
        }
        private void DeathLoopEvent()
        {
            activePlayer.Player.DeathLoopOverlay = true;
            activePlayer.Player.DeathLoopAudio = true;
            PushTest("You have been slain by a brigand!");
            PushTest("You have been slain by a brigand!");
            PushTest("You have been slain by a brigand!");
            PushTest("You have been slain by a brigand!");
        }

        private void AfkAttackedEvent()
        {
            activePlayer.Player.AfkAttackedAudio = true;
            activePlayer.Player.AfkAttackedOverlay = true;
            // The alert only fires while eqgame is not focused, which is the case when
            // testing from the settings window.
            PushTest("a giant rat hits YOU for 15 points of damage.");
        }

        // calls IN, then OUT 7 seconds later; the banner goes away by itself
        private void InOutCallsEvent()
        {
            activePlayer.Player.InOutCallsOverlay = true;
            activePlayer.Player.InOutCallsAudio = true;
            PushTest("You resist the Dragon Roar spell!");
            PushTest("You resist the Stun Breath spell!");
        }
    }
}
