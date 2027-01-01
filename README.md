# PigParse
<img width="1892" alt="image" src="https://github.com/smasherprog/EqTool/blob/main/Example.png?raw=true">

<h2>THIS PROGRAM WORKS SOLELY BY READING YOUR LOG FILE.</h2>
 
Instructions:
<ul>
<li>
<h2>Project 1999: Download <a href="https://github.com/smasherprog/EqTool/releases/download/5.27.11.4/EQTool_P995.27.11.4.zip">Windows P99</a>, Unzip it and run EQTool.exe</h2>
</li> 
 <li>
<h2>Linux Project 1999 Download <a href="https://github.com/smasherprog/EqTool/releases/download/5.27.11.4/EQTool_Linux5.27.11.4.zip">Linux P99</a>, Unzip it and run EQTool.exe</h2>
  <p>For WINE help check out https://github.com/brandor5/eqtool-wine-setup</p>
</li>
 <li><h3><a href="https://discord.gg/pp3sM4wFEE">Discord</a></h3></li>
<li>The program runs in the system tray. Look there to reopen spells window or settings! Program will check for updates on startup and self update if required, but if you want to check for a new Update, use the menu in the system tray!</li> 
</ul>
Features:
<br/>
<ul>
<li>Window snapping: drag a window near another window or a screen edge and it snaps into place. Snapped windows move together as a group, and holding Shift while dragging moves one window on its own. Turn it on in Settings -> General -> Overlay Windows -> Snap windows.</li>
<li>Boat timers are built in. (Can be toggled off in settings.)</li>
<li>Full trigger system: create your own triggers with display text, text-to-speech, sounds, timers, and counters, and organize them in folders. A trigger can fire on log text or when a spell you choose lands on you. There is also a Built In library of ready-made triggers that you can turn on or off with one click.</li>
<li>Random rolls show up in the Triggers window. (Can be toggled off in settings.)</li>
<li>See others on the map in real time. Choose Everyone or Guild Only in Settings -> General -> Map -> Location Share.</li>
<li>Tombstones on the map: when you die, a tombstone marks the spot for you and the others you share your location with. It goes away when you are resurrected or after 2 hours, or right click it to delete it from your map. Use /loc so pigparse knows where you are.</li>
<li>Tracking radius circles on the map for classes that can track. Choose whose are drawn (Everyone, Guild Only or No One) in Settings -> General -> Map.</li>
<li>Kael faction pull timer automatically added for everyone regardless of what zone you are in. (Can be toggled off in settings.)</li>
<li>Scout timer automatically added for everyone regardless of what zone you are in. THIS IS AN ESTIMATE! (Can be toggled off in settings.)</li>  
<li>Ring 8 timer automatically added for everyone regardless of what zone you are in. THIS IS AN ESTIMATE! (Can be toggled off in settings.)</li>  
<li>Ring War: when the Ring War starts, the full set of wave/round timers, including Narandi, is automatically generated for you.</li>
<li>Quillmane timer: at level 45 and up, every mob that dies near you in South Karana starts a 78 second Quillmane timer.</li>
<li>Avatar of War lockout timer and Death Touch (Fright/Dread) timers are automatically tracked.</li>
<li>Pet tracking: the Mob Info window shows your pet's stats and works out its rank from how hard it hits.</li>
<li>Kill timer detection: When you kill a mob sometimes you miss the slain message. Now, when you miss the slain message, if you get either an exp message or a faction message a timer will appear correctly. Since it is unknown what the name of the mob is that died when you received a faction message only, the name of the timer is 'Faction Slain' or 'Exp Slain'.</li> 
<li>Detect EQ directory location instead of user required to enter it.</li> 
<li>Detect Spells cast on others (this is a best guess as I am reading the log file so chloroplast and Regrowth of the growth have the same message)</li>
<li>Filter spells shown on other players by class</li> 
<li>Remove Spells from List if "Worn off message occurs"</li> 
<li>Mob Info Window gives details about mobs that you con in game.</li>
<li>Automatically remove dead npc/player from the spell list.</li> 
<li>Auto detect level and class, from spells and from disciplines!</li>
<li>DPS Meter window: each fight shows damage per second from the first hit to the last. All-time best, current session and last session show your best 12 second burst, so you can compare setups.</li>
<li>The following spells have counters that are automatically tracked: <br/>Mana Sieve<br/> LowerElement (Flux Staff Effect)<br/> Concussion<br/> Flame Lick<br/> Jolt<br/> Cinder Jolt<br/> Rage of Vallon<br/> Waves of the Deep Sea<br/> Anarchy<br/> Breath of the Sea<br/> Frostbite<br/> Judgment of Ice<br/> Storm Strike<br/> Shrieking Howl<br/> Static Strike<br/> Rage of Zek<br/> Blinding Luminance<br/> Flash of Light</li> 
<li><b>Built-In Trigger Library</b>: ready-made triggers organized into <b>Combat</b>, <b>Encounters</b> (per-zone folders), and <b>Utility</b> in the Triggers settings tab (marked with a gold lock). Each can be enabled/disabled individually; their outputs and timers can be customized, and triggers you haven't edited receive fixes automatically with updates. Includes:
<ul>
<li>30+ raid AOE countdown timers for Temple of Veeshan, Veeshan's Peak, Skyshrine, Sebilis, Skyfire, Sol B, Permafrost, Dragon Necropolis, Plane of Growth, Western Wastes, Dreadlands and Emerald Jungle. They start when you are hit or resist, and most also start when someone near you is hit.</li>
<li>Enrage, Dragon Roar (with 36 second timer), VP Hoskar Resto (Diseased Cloud), Death Touch (Fright/Dread) and Avatar of War lockout.</li>
<li>FTE (includes Guild), plus the FTE rule timers: 97% and 96% rules (Zlandicar, Dozekar, Yelinak; set for your server) and the Lodizal 5 minute rule.</li>
<li>Debuff calls: when someone calls a Shaman Slow, Enchanter Slow, Tash, Malo or Malosini on a mob in ooc, shout or guild, it is shown, spoken and given a timer under that mob.</li>
<li>Combat: Charm Break, Root Break, Failed Feign, Taunt Success, NPC Gating, Resists and Spell Worn Off.</li>
<li>Utility: Tells You, Group Invite, Levitate/Invis fading, Drowning, Zone Entry and Exp Timer (off until you turn it on).</li>
<li>Spell feedback alerts: fizzle, interrupt, out of mana, target out of range, did not take hold, and more.</li>
</ul>
</li>
<li><b>Zlandicar in and out calls</b>: a banner and a voice tell you when to go IN and when to get OUT, so you don't get stunned or feared. Calls come only from Stun Breaths and Dragon Roars pigparse has seen, no matter who they hit. It only says IN after it has seen both, and if it misses either one it says STAY OUT.</li>
<li>The following Audio/Visual alerts are also available: <br/>Bard hit counts (how many targets a bard's area song reached, resists included)<br/> Death Loop<br/> AFK Attacked (something is attacking you while EverQuest is not the active window)<br/> and <b>CH Chain</b>, with a warning when it is your turn</li>
<li>Trigger editor quality of life: triggers can be restricted to a specific zone, you can pick any color for the text and the timer bar, the text size can be set for each message, and the Test box auto-generates a log line that fires the trigger so you can try it instantly.</li>
<li>Spell colors: choose the background and text color of any spell in the Triggers window, for all your characters, in Settings -> Spells.</li>
<li>Kill timers on the map for easy TOD tracking! (Can be toggled off in settings.)</li>
<li>All P99 disciplines (melee and hybrid) show in the timers window with their P99 durations, and their cooldowns shorten with level the way P99's do. Your own also count down in the overlay until they end.</li>
<li>Pricing information in Mob info window.</li>
<li>Save spells cast on you when you log out so when you log back in they resume counter!</li>
<li>Raid Mode Detection: when there are spells on more than 10 players and mobs, the Triggers window gets slimmed down. On other players, it only shows buffs that your class can cast on others. For example, if you are a cleric, it will only show cleric buffs. Your own buffs always show. This makes the window actually useful on raids. When raid mode is on, the color of the Triggers window switches to red. Click the R button in the Triggers window to turn it off or back on.</li>
<li>Maps</li>
 <li>Automatic self update.</li>
<li>Per-server Friends list management that can be pushed to all of your character files.</li>
<li>UI helpers: apply a master class UI file to all characters, and a Night Vision graphics fix.</li>
<li>UI File Sync: back up your character UI files and sync them between computers. Requires logging in with Discord, and is off until you turn it on in Settings -> General.</li>
<li>Character profiles: log in with Discord, then run /outputfile inventory in game. pigparse uploads your inventory and shows your gear, item stats, weight and bank in Settings -> Characters.</li>
<li>Automatic log archiving when your log file grows past a configurable size.</li>
<li>Custom Map loading: if there is a folder called <b>maps</b> next to EQTool.exe, it is checked for map files first. If it has no files for the zone, the built in map is used.</li>
<li>Custom Timers (see <a href="#custom-timers-pigtimers">below</a>)</li>
</ul>
<a href="https://youtu.be/gJvBndD36cs?si=z1HtYx3-rzvg_JTR">
  <img src="https://markdown-videos-api.jorgenkh.no/youtube/gJvBndD36cs" alt="Watch the video" width="600">
</a>

<h5>Ch format is loosely: TAG POSITION CH TARGET</h5>
<ul> 
 <li>
  TAG is optional and can be used to filter out other chains that are going on. For example, if you TAG is CA, it will only show chains that have that TAG in it.
 </li>
 <li>
  POSITION must be 3 in length (Unless Ramp chain, in which case code looks for RAMP[NUMBER]), and follow a format of: 001-999; or AAA-ZZZ
 </li>
 <li>The characters " ch " must be present in the line, capitalization doesnt matter.</li>
 <li>All instances of TAG are stripped out of text. The characters " ch " are stripped out. The first group of 3 characters that are either all the same letter or a number are assigned as the position. </li>
 <li>All instances of Position are stripped out of the text. All non alphanumeric are stripped out of the text. What remains is the target.</li>
</ul>
<p>Chain position MUST BE 3 in length and letters must all be the same, for example: 001; or 013; or aaa; or QQQ. <br/> Ramp chain format is special and RAMP1 through RAMP999 are allowed. The following are included in tests that are supported, This is not all the possible ways, but to show examples of what i have support for!</p></p>

<ul>
<li>Curaja shouts, 'GG 014 CH -- Wreckognize'</li>
<li>Hanbox shouts, 'GG 001 CH -- Beefwich'</li>
<li>Hanbox shouts, 'GG 001 CH --Beefwich'</li>
 <li>Hanbox shouts, 'GG 001 CH --Beefwich 001'</li>
<li>Wartburg says out of character, 'CA 004 CH -- Sam'</li>
 <li>Wartburg says out of character, '004 CH - Sam'</li>
  <li>Hanbox tells the guild, 'GG 001 CH --Beefwich'</li>
  <li>You say out of character, 'CA 002 CH -- Aaryk'</li>
  <li>Windarie auctions, '111 --- CH << Mandair  >> --- 111'</li>
  <li>Mutao auctions, '777 CH <>> Mandair <<> 777'</li>
  <li>Mutao auctions, 'AAA CH <>> Mandair <<> AAA'</li>
  <li>Mutao auctions, 'GGG AAA CH <>> Mandair <<> AAA'</li>
  <li>Mutao auctions, 'BBB CH <>> Mandair <<> BB'</li>
  <li>Mutao auctions, 'AAA CH <>> Mandair <<>'</li>
  <li>Hanbox shouts, 'CA RAMP1 CH --Beefwich'</li>
  <li>Hanbox shouts, 'RAMP2 CH --Beefwich'</li>
  <li>Hanbox shouts, 'CH - name - 001'</li> 
</ul>
<h3>Custom Timers (PigTimers)</h3>
<ul>
All below commands work in tells (keep them private!) or regular say (share with your friends!)

      /t StartTimer-duration
      /t StartTimer-duration-label
 or 

      /say StartTimer-duration
      /say StartTimer-duration-label
 where
 
      "StartTimer" is the identifying marker ("PigTimer" also works as an alias)
      "duration" can be in time formats:
           hh:mm:ss
           mm:ss
           seconds
      "label" can contain any character, number, or underscore, but cannot have blank spaces

      "StartTimer", "duration", and "label" should be separated by a - dash

  This can be in a tell (that only you will see), or in any visible channel (which others see).


Examples:

      StartTimer-30                      30 second timer, with no label
      StartTimer-10-TenSeconds           10 second timer, with label
      StartTimer-10:00-TenMinutes        10 minute timer, with label
      StartTimer-10:00:00-TenHours       10 hour timer, with label
      StartTimer-120-description         120 second timer, with label 'description'
      StartTimer-6:40-Guard_George       6 minutes 40 second timer, with label 'Guard_George'
      StartTimer-1:02:00-LongTimer       1 hour, 2 minute timer, with label 'LongTimer'

</ul>
<h3>User Defined Trigger Tokens</h3>
<p>When you create a User Defined Trigger, the <b>Search Text</b> (and the output/display/TTS fields) can use simplified placeholder tokens instead of raw regular expressions. The tokens are expanded for you before the pattern is compiled to a real regex.</p>
<ul>
 <li>
  <b>{name}</b> — a <i>capture</i> token. It matches a word or phrase (letters, numbers, spaces, and the <code>`</code> backtick that appears in many mob names) and stores it under that name. Reuse the same <code>{name}</code> in the output to print what was captured. You can use any name you like (e.g. <code>{target}</code>, <code>{damage}</code>) and as many as you want.
 </li>
 <li>
  <b>{c}</b> — a <i>current character</i> macro. It is replaced with the name of the character you are currently logged in as, <b>before</b> the pattern is matched. It captures nothing — think of it as "put my own name here". It works in the Search Text and in every output field (display text, alert text, text-to-speech). The substituted name is matched literally and is case-insensitive, and it automatically follows you when you switch characters.
 </li>
 <li>
  <b>{COUNTER}</b> — a <i>match counter</i> macro. It is replaced with the number of times this trigger has matched. It works in the <b>Display Text</b>, <b>Text to Say</b>, and <b>Timer Name</b> output fields (case-insensitive). The count starts at <code>1</code> on the first match and grows with each match. It starts over whenever you switch characters, and if you enable the reset time on the trigger's <b>Counter</b> tab it also goes back to zero after that period of inactivity; otherwise it keeps counting for the session.
 </li>
</ul>
<p>Examples (assume you are logged in as <b>Gandalf</b>):</p>
<ul>
 <li>
  <b>Search Text:</b> <code>{c} has been slain by {s}</code><br/>
  <b>Display / TTS:</b> <code>{c} died to {s}!</code><br/>
  Matches the log line <code>Gandalf has been slain by a Balrog</code> and outputs <code>Gandalf died to a Balrog!</code>
 </li>
 <li>
  <b>Search Text:</b> <code>^{c} has fallen to the ground</code><br/>
  <b>Display / TTS:</b> <code>Failed feign death</code><br/>
  Matches the log line <code>Gandalf has fallen to the ground</code> and outputs <code>Failed feign death</code>.
  Would not fire on <code>SomeoneElse has fallen to the ground</code>.
 </li>
 <li>
  <b>Search Text:</b> <code>You begin casting {spell}</code><br/>
  <b>TTS:</b> <code>{c} is casting {spell}</code><br/>
  Uses <code>{c}</code> in the output only, to speak your own name.
 </li>
</ul>
<p>Note: <code>{c}</code> is a macro, not a capture group, so it always resolves to whoever is currently logged in. If no character is detected yet, it expands to nothing.</p>

<img width="1624" alt="image" src="https://github.com/smasherprog/EqTool/assets/3393733/3c53a1d8-44c4-499b-9e92-ea5d5f38275e">
<h4>CH Chain overlay Below</h4>
 <img width="1174" alt="update1" src="https://github.com/smasherprog/EqTool/assets/3393733/86c08360-48d9-42c4-9a86-7fea652d8133">
 <h4>FTE Overlay (includes Guild)</h4>
<img width="1548" alt="image" src="https://github.com/smasherprog/EqTool/assets/3393733/92446f74-3f7b-4957-a712-43fe9d6a3191">

<h4>System Tray Icon</h4>
<img width="152" alt="image" src="https://user-images.githubusercontent.com/3393733/212717141-6e26b9af-660a-493d-9f73-2c3464b7c224.png">

<h3>FAQS</h3>
<h4>Why does chrome warn me?</h4> 
<img alt="image" src="https://user-images.githubusercontent.com/3393733/223326270-a079946d-57dc-41dd-a58e-f46a0c776b54.png">
<ul>
<li>Ignore it and download!</li> 
</ul>
<h4>Why does windows pop up a blue screen?</h4> 
<img height="300" alt="image" src="https://user-images.githubusercontent.com/3393733/223328194-0946d278-09dc-4504-bed8-172d63fa98e0.png">
<ul>
<li>Press More info and "Run anyway"</li> 
</ul>
<h4>Why does the program not start?</h4> 
<img height="300" alt="image" src="https://user-images.githubusercontent.com/3393733/223326377-7cab3be5-bee5-4029-b513-0e8b2ff0bb78.png">
<ul>
<li>In the above image, you are running the exe from INSIDE the zip. You must first EXTRACT the exe, then you can run it!</li> 
</ul>
<h4>Why does my settings window say Configuration missing?</h4> 
<img alt="image" src="https://user-images.githubusercontent.com/3393733/222051822-fc4b750d-2efa-4eb9-bc00-589d3cc5b781.png">
<ul>
<li>pigparse was unable to automatically detect your P99 install folder. You must specify it yourself!</li>
<li>pigparse detected that eq logging is turned off. You must click enable logging. This will turn on EQ's logging which is where pigparse gets information from.</li>
</ul>

<h4>Do I have to set my class and level?</h4> 
<ul>
<li>If you cast spells pigparse will automatically detect your class and level once you start casting spells.</li>
<li>You should still enter your class and level. It helps ensure calculations on spell durations are accurate.</li>
</ul>

<h4>I only care about spells cast on me, not everyone else!</h4> 
<ul>
<li>Great, goto Settings -> Text & Audio Alerts and make sure 'Spells Me only' is checked.</li> 
</ul>

<h4>I only want to see cleric buffs; there are too many buffs to see!</h4> 
<ul>
<li>Great, goto Settings -> Text & Audio Alerts and make sure that cleric is the only class selected in the 'Class Filters' section.</li> 
</ul>

<h4>I have everything working, but i dont see my location on the map, why?</h4> 
<ul>
<li>You need to type /loc into chat so that your location is feed to the log file.</li> 
<li>Normally, players create a hotkey that is bound to their movement keys. Then add a /loc so that each time you move, the macro for /loc is called.</li> 
<li>I set up my movement keys 'a' and 'd' to activate my hotbar 1 macro which has a /loc in it.</li> 
</ul>

<h4>How do i get the latest update?</h4> 
<ul>
<li>Goto the system tray, click the pig icon and goto check for updates.</li> 
<li>Updates are checked for every timee the application starts as well.</li> 
<li>If an update is available it will download and start the new version. The old version will be deleted.</li> 
</ul>

<h4>Why do the spell effect still show for dead npcs?</h4> 
<ul>
<li>This program reads your log file. So, if you were too far away to see the 'slain' message, then there is no way for pigparse to know the npc is dead.</li> 
</ul>

<h4>Why do I still see spells on NPCs even though I checked 'Spells Me only'?</h4> 
<ul>
<li>'Spells Me only' hides spells on other players. Spells on NPCs, like slow and tash, always show.</li>
</ul>

<h4>How do I remove an NPC/Player from the spell list?</h4> 
<img alt="image" src="https://user-images.githubusercontent.com/3393733/222474771-41cc3276-9a9e-4a30-b868-5fb4d0b87de4.png">
<ul>
<li>This can happen for many reasons. The most common being that they left the group and you want to remove them from the list.</li>
<li>Click the Trashcan next to the next and that NPC/Player will be removed from the list. This is a one-time action and if you cast on them again, they will reappear.</li> 
</ul>

<h4>Where and how are sieves tracked?</h4>  
<img alt="image" src="https://user-images.githubusercontent.com/3393733/230679391-92754265-ec66-4643-ad30-5b6e4cdd164b.png">
<ul>
<li>Every time a message for the enchanter Mana sieve spell is encountered, the counter is incremented.</li>
<li>So, if you are in range of the sieve messages, you will have an accurate count in the Triggers window.</li> 
</ul>

<h4>What is this DPS session tracking?</h4>  
<img alt="image" src="https://user-images.githubusercontent.com/3393733/230679632-732b2d60-e471-4508-bcfe-720f37ae2c35.png">
<ul>
<li>The first row is the saved fight data which shows all-time-best DPS, Biggest hit and Total Damage.</li>
<li>Current Session is best DPS, Biggest hit and Total Damage, except the timeframe starts when you logged on.</li>
<li>Last Session is the old session data. You can use this to compare weapon swapping and different setups.</li>
</ul>

<h4>Why cant I see others DPS? I only see my own!</h4>  
<img alt="image" src="https://user-images.githubusercontent.com/3393733/232231377-1259ae63-f644-4e49-a246-8f1101f71190.png">
<ul>
<li>Turn on others hits in your eqsettings!</li>
</ul>

<h4>I messed up my triggers, how do I start over?</h4>
<ul>
<li>Goto Settings -> General -> Reset Triggers.</li>
<li>WARNING: this deletes ALL triggers and folders (including any you created) and restores the built-in defaults.</li>
</ul>

<h4>Map timers, how do they work?</h4>  
<ul>
<li>When a mob dies near you, a kill timer is added to the map where you are standing. Use /loc so pigparse knows where that is.</li>
<li>To turn this off, uncheck 'Map Kill timers' in Settings -> General -> Map.</li>
<li>You can move the timer around by dragging it.</li>
<li>You can delete the timer by right clicking over it and clicking the delete option.</li>
<li>Timer color starts at Green and changes to Red the closer it gets to zero time remaining. Timers will last for 4 minutes after the time has expired then automatically remove themselves.</li>
</ul>

<h4>How do I snap windows together?</h4>
<ul>
<li>Go to Settings -> General and check "Snap windows" in the Overlay Windows section. It is off by default.</li>
<li>Drag a window close to another window or to the edge of the screen and it snaps into place. Windows snapped side by side also line up their tops or bottoms, and stacked windows line up their sides.</li>
<li>When you drag a window, every window snapped to it moves along with it, including windows snapped to those windows.</li>
<li>To pull a window out of a group, hold Shift when you start dragging it. That window moves on its own and the rest stay where they are.</li>
<li>There is nothing to set up for groups: any windows that are touching when you start a drag move together, so groups still work after restarting the program.</li>
<li>The event overlay does not snap, and minimized or maximized windows are left out.</li>
</ul>
