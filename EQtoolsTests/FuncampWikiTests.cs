using EQTool.ViewModels.MobInfoComponents;
using EQToolShared.P99Wiki;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace EQtoolsTests
{
    /// <summary>
    /// p99.funcamp.net pages, converted by FuncampWikiParser, must parse in MobInfoViewModel the way
    /// wiki.project1999.com wikitext did. The pages below are made up but follow the site's layout.
    /// </summary>
    [TestClass]
    public class FuncampWikiTests
    {
        private const string MobPage = @"<!DOCTYPE html>
<html lang=""en""><head><title>Test Gnoll - Project 1999 Wiki</title>
<script>if(window.mw){
mw.config.set({""wgNamespaceNumber"":0,""wgPageName"":""Test_Gnoll"",""wgTitle"":""Test Gnoll"",""wgAction"":""view"",""wgCategories"":[""NPCs"",""Named Mobs""]});
}</script></head>
<body><div id=""bodyContent"" class=""mw-body""><div id=""contentSub""></div>
<div id=""mw-content-text"" lang=""en"" dir=""ltr"" class=""mw-content-ltr""><div class=""era right-float-era classic-era""><a href=""/Category:Classic_Era"" title=""Category:Classic Era"">Classic Era</a></div>
<span style=""float:right""><a href=""/File:Npc_test_gnoll.png"" class=""image"" title=""Test Gnoll""><img alt=""Test Gnoll"" src=""/images/Npc_test_gnoll.png"" width=""354"" height=""494"" /></a></span>
<table cellspacing=""3"" class=""mobStatsBox"">
<tr><th bgcolor=""#cedff2""> Test Gnoll<a rel=""nofollow"" class=""external autonumber"" href=""https://example.invalid/x"">[1]</a>
</th></tr><tr><td> <b>Race:</b> Gnoll
</td></tr><tr><td> <b>Class:</b> <a href=""/Warrior"" title=""Warrior"">Warrior</a>
</td></tr><tr><td> <b>Level:</b> 4-6
</td></tr><tr><th bgcolor=""#f3f8fd""> Spawn
</th></tr><tr><td> <b>Zone:</b> <a href=""/Qeynos"" title=""Qeynos"">North Qeynos</a>
</td></tr><tr><td> <b>Location:</b> 100% @ (1210, 480)
<p><br />
</p>
</td></tr><tr><td> <b>Respawn Time:</b> 7 minutes
</td></tr><tr><th bgcolor=""#f3f8fd""> Stats
</th></tr><tr><td> <b>AC:</b> 38
</td></tr><tr><td> <b>HP:</b> 39 <span class=""ddb"">(2)</span>
</td></tr><tr><td> <b>Damage per hit:</b> 1  - 10
</td></tr><tr><td> <b>Attacks per round:</b> 1 <span class=""ddb"">(100%)</span>
</td></tr><tr><td> <b>Special:</b> Summon, Enrage, <a href=""/Lava_Breath"" title=""Lava Breath"">Lava Breath</a>
</td></tr></table>
<div class=""mobPageDiv"">
<h3> <span class=""mw-headline"" id=""Description""> Description </span></h3>
<p>A test mob | with a pipe.</p>
<h3> <span class=""mw-headline"" id=""Known_Loot""> Known Loot </span></h3>
<ul>
<li> <a href=""/Rusty_Weapons"" title=""Rusty Weapons"">Rusty Weapons</a>                  <span class=""drare"">(Rare)</span> <span class=""ddb"">[1] 1x 25% (34%)</span></li>
<li> <div class=""hbdiv""><a href=""/Gnoll_Fang"" title=""Gnoll Fang"">Gnoll Fang</a><span class=""hb""><div class=""itemtopbg""><div class=""itemtitle"">Gnoll Fang</div></div>
<div class=""itembg""><div class=""itemdata""><p>NO DROP<br />Effect: <a href=""/Spell:_Other"" title=""Spell: Other"">Other</a><br /></p></div></div><div class=""itembotbg""></div>
</span></div>                     <span class=""drare"">(Always)</span> <span class=""ddb"">[Overall: 55.0%]</span></li>
<li> <a href=""/Spell:_Lull"" title=""Spell: Lull"">Spell: Lull</a> <span class=""drare"">(Uncommon)</span></li>
<li> Level 1-10 Spells <span class=""drare"">(Uncommon)</span></li>
</ul>
<h3> <span class=""mw-headline"" id=""Factions""> Factions </span></h3>
<ul><li> <a href=""/Sabertooths_of_Blackburrow"" title=""Sabertooths of Blackburrow"">Sabertooths of Blackburrow</a> <span class=""profac"">(-1)</span></li></ul>
<h3> <span class=""mw-headline"" id=""Opposing_Factions""> Opposing Factions </span></h3>
<ul><li> <a href=""/Guards_of_Qeynos"" title=""Guards of Qeynos"">Guards of Qeynos</a> <span class=""oppfac"">(1)</span></li>
<li> <a href=""/Merchants_of_Qeynos"" title=""Merchants of Qeynos"" class=""mw-redirect"">Merchants of Qeynos</a> <span class=""oppfac"">(1)</span></li></ul>
<h3> <span class=""mw-headline"" id=""Related_Quests""> Related Quests </span></h3>
<ul><li> None</li></ul>
<p><br /></p></div></div>
<div class=""printfooter"">x</div></div></body></html>";

        private const string DisambiguationPage = @"<html><head><script>if(window.mw){
mw.config.set({""wgNamespaceNumber"":0,""wgPageName"":""Ancient_Cyclops"",""wgTitle"":""Ancient Cyclops"",""wgRedirectedFrom"":""An_ancient_cyclops""});
}</script></head><body><div id=""contentSub"">(Redirected from An ancient cyclops)</div>
<div id=""mw-content-text"" class=""mw-content-ltr""><div class=""era right-float-era classic-era""><a href=""/Category:Classic_Era"" title=""Category:Classic Era"">Classic Era</a></div>
<div style=""font-size:90%""><i>Were you looking for <a href=""/An_ancient_cyclops_(Ocean_of_Tears)"" title=""An ancient cyclops (Ocean of Tears)"">An ancient cyclops (Ocean of Tears)</a>?</i></div>
<div style=""font-size:90%""><i>Were you looking for <a href=""/An_ancient_cyclops_(Southern_Ro)"" title=""An ancient cyclops (Southern Ro)"">An ancient cyclops (Southern Ro)</a>?</i></div>
<p>Cyclopes roam the coasts. <a href=""/Cyclops_Race"" title=""Cyclops Race"">More</a>.</p></div></body></html>";

        private const string ZonePage = @"<html><head><script>if(window.mw){
mw.config.set({""wgPageName"":""Qeynos"",""wgTitle"":""Qeynos""});
}</script></head><body><div id=""mw-content-text"" class=""mw-content-ltr""><h2><span class=""mw-headline"" id=""Overview"">Overview</span></h2><p>A city. See <a href=""/Qeynos_Hills"" title=""Qeynos Hills"">Qeynos Hills</a>.</p></div></body></html>";

        private static MobInfoViewModel ParseMob(string html, string requestedName)
        {
            var page = FuncampWikiParser.Parse(html, requestedName);
            Assert.AreEqual(WikiPageKind.Mob, page.Kind);
            return new MobInfoViewModel { Results = page.Wikitext };
        }

        [TestMethod]
        public void MobPage_Stats()
        {
            var model = ParseMob(MobPage, "Test Gnoll");
            Assert.AreEqual("Test Gnoll", model.Name);
            Assert.AreEqual("Gnoll", model.Race);
            Assert.AreEqual("Warrior", model.Class);
            Assert.AreEqual("4-6", model.Level);
            Assert.AreEqual("38", model.AC);
            Assert.AreEqual("39", model.HP);
            Assert.AreEqual("2", model.HPRegen);
            Assert.AreEqual("1", model.AttacksPerRound);
            Assert.AreEqual("100%", model.AttackSpeed);
            Assert.AreEqual("1 - 10", model.DamagePerHit);
            Assert.AreEqual("https://p99.funcamp.net/images/Npc_test_gnoll.png", model.ImageUrl);
            Assert.AreEqual("https://p99.funcamp.net/Test_Gnoll", model.Url);
        }

        [TestMethod]
        public void MobPage_Specials()
        {
            var model = ParseMob(MobPage, "Test Gnoll");
            CollectionAssert.AreEqual(new[] { "Summon", "Enrage", "Lava Breath" }, model.Specials.Select(a => a.Name).ToList());
            Assert.AreEqual("https://p99.funcamp.net/Lava_Breath", model.Specials[2].Url);
            Assert.AreEqual(string.Empty, model.Specials[0].Url);
        }

        [TestMethod]
        public void MobPage_KnownLoot()
        {
            var model = ParseMob(MobPage, "Test Gnoll");
            CollectionAssert.AreEqual(
                new[] { "Rusty Weapons", "Gnoll Fang", "Spell: Lull", "Level 1-10 Spells (Uncommon)" },
                model.KnownLoot.Select(a => a.Name).ToList());
            Assert.AreEqual("https://p99.funcamp.net/Gnoll_Fang", model.KnownLoot[1].Url);
            Assert.AreEqual(string.Empty, model.KnownLoot[3].Url);
        }

        [TestMethod]
        public void MobPage_FactionsAndQuests()
        {
            var model = ParseMob(MobPage, "Test Gnoll");
            CollectionAssert.AreEqual(new[] { "Sabertooths of Blackburrow (-1)" }, model.Factions.Select(a => a.Name).ToList());
            Assert.AreEqual("https://p99.funcamp.net/Sabertooths_of_Blackburrow", model.Factions[0].Url);
            CollectionAssert.AreEqual(new[] { "Guards of Qeynos (1)", "Merchants of Qeynos (1)" }, model.OpposingFactions.Select(a => a.Name).ToList());
            CollectionAssert.AreEqual(new[] { "None" }, model.RelatedQuests.Select(a => a.Name).ToList());
        }

        [TestMethod]
        public void MobPage_WikitextHasNoHtml()
        {
            var page = FuncampWikiParser.Parse(MobPage, "Test Gnoll");
            Assert.DoesNotContain("<", page.Wikitext);
            Assert.StartsWith("{{Namedmobpage\n", page.Wikitext);
            Assert.EndsWith("}}", page.Wikitext.TrimEnd());
            Assert.AreEqual("Test_Gnoll", page.PageName);
        }

        [TestMethod]
        public void Parse_DisambiguationPage()
        {
            var page = FuncampWikiParser.Parse(DisambiguationPage, "an ancient cyclops");
            Assert.AreEqual(WikiPageKind.Disambiguation, page.Kind);
            Assert.AreEqual("Ancient_Cyclops", page.PageName);
            CollectionAssert.AreEqual(new[] { "An ancient cyclops (Ocean of Tears)", "An ancient cyclops (Southern Ro)" }, page.DisambiguationTitles);
            Assert.AreEqual("An ancient cyclops (Southern Ro)", WikiDisambiguation.Choose(page.DisambiguationTitles, "sro"));
            Assert.AreEqual("An ancient cyclops (Ocean of Tears)", WikiDisambiguation.Choose(page.DisambiguationTitles, "oot"));
        }

        [TestMethod]
        public void OtherPage()
        {
            var page = FuncampWikiParser.Parse(ZonePage, "Qeynos");
            Assert.AreEqual(WikiPageKind.Other, page.Kind);
            Assert.AreEqual(string.Empty, page.Wikitext);
        }

        [TestMethod]
        public void Disambiguation_PicksThePageForTheZone()
        {
            var titles = new[] { "Orc Legionnaire (Crushbone)", "Orc Legionnaire (Deathfist)" };
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, "Crushbone"));
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, "crushbone"));
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, null));
            Assert.AreEqual("Orc Legionnaire (Deathfist)", WikiDisambiguation.Choose(titles, "oasis"));
        }

        [TestMethod]
        public void Disambiguation_MatchesEveryNameOfTheZone()
        {
            var titles = new[] { "A Froglok Shaman (Lower Guk)", "A Froglok Shaman (Upper Guk)" };
            Assert.AreEqual("A Froglok Shaman (Upper Guk)", WikiDisambiguation.Choose(titles, "guktop"));
            Assert.AreEqual("A Froglok Shaman (Lower Guk)", WikiDisambiguation.Choose(titles, "gukbottom"));

            titles = new[] { "A Guard (North Karana)", "A Guard (South Karana)", "A Guard (Sleeper's Tomb)" };
            Assert.AreEqual("A Guard (South Karana)", WikiDisambiguation.Choose(titles, "southkarana"));
            Assert.AreEqual("A Guard (Sleeper's Tomb)", WikiDisambiguation.Choose(titles, "sleeper"));
            Assert.IsNull(WikiDisambiguation.Choose(titles, "crushbone"));
        }

        [DataTestMethod]
        [DataRow("qcat", "A Gelatinous Cube (Qeynos Aqueducts)", "A Gelatinous Cube (Runnyeye Citadel)")]
        [DataRow("runnyeye", "A Gelatinous Cube (Runnyeye Citadel)", "A Gelatinous Cube (Qeynos Aqueducts)")]
        [DataRow("beholder", "An Evil Eye (Beholder's Maze)", "An Evil Eye (Eastern Karana)")]
        [DataRow("lakerathe", "A bandit (Lake Rathe)", "A bandit (Eastern Karana)")]
        [DataRow("felwitheb", "Merchant Tyslin (South Felwithe)", "Merchant Tyslin (North Felwithe)")]
        [DataRow("gfaydark", "Orc Pawn (Crushbone)", "Orc Pawn (Deathfist)")]
        [DataRow("commons", "Orc Pawn (Deathfist)", "Orc Pawn (Crushbone)")]
        [DataRow("wakening", "A Geonid (WL)", "A geonid (CC)")]
        [DataRow("crushbone", null, "A bandit (Eastern Karana)")]
        public void Disambiguation_KnowsTheWikisOwnZoneNames(string zone, string expected, string other)
        {
            Assert.AreEqual(expected, WikiDisambiguation.Choose(new[] { other, expected }, zone));
        }

        [TestMethod]
        public async Task Lookup_SnitchIsCachedPerZone()
        {
            var client = new FuncampWikiClient(new HttpClient(new FakeSite(("/Snitch", MobPage), ("/Snitch_(PoM)", MobPage), ("/Fippy_Darkpaw", MobPage))));
            Assert.IsTrue((await client.LookupAsync("Snitch", "mischiefplane")).ZoneSpecific);
            Assert.IsTrue((await client.LookupAsync("Snitch", "nektulos")).ZoneSpecific);
            Assert.IsFalse((await client.LookupAsync("Fippy Darkpaw", "qeytoqrg")).ZoneSpecific);
        }

        [TestMethod]
        public void MobPage_CommasInLinkTitlesDoNotSplitThem()
        {
            var html = MobPage
                .Replace(@"<a href=""/Lava_Breath"" title=""Lava Breath"">Lava Breath</a>", @"<a href=""/Breath,_Lava"" title=""Breath, Lava"">Lava Breath</a>, Uncharmable")
                .Replace("<ul><li> None</li></ul>", @"<ul><li> <a href=""/Talisen,_Bow_of_the_Trailblazer"" title=""Talisen, Bow of the Trailblazer"">Talisen</a></li></ul>")
                .Replace(@"title=""Rusty Weapons"">", @"title=""Rusty, Old Weapons"">");
            var model = ParseMob(html, "Test Gnoll");
            CollectionAssert.AreEqual(new[] { "Summon", "Enrage", "Breath, Lava", "Uncharmable" }, model.Specials.Select(a => a.Name).ToList());
            Assert.AreEqual("https://p99.funcamp.net/Breath,_Lava", model.Specials[2].Url);
            CollectionAssert.AreEqual(new[] { "Talisen, Bow of the Trailblazer" }, model.RelatedQuests.Select(a => a.Name).ToList());
            Assert.AreEqual("Rusty, Old Weapons", model.KnownLoot[0].Name);
        }

        // The stats box shows the in-game name, which is not always the page's title.
        [TestMethod]
        [DataRow("A_Faerie_Dragon", "a faerie dragon", "https://p99.funcamp.net/A_Faerie_Dragon")]
        [DataRow("Cazic_Thule_(God)", "Cazic Thule", "https://p99.funcamp.net/Cazic_Thule_(God)")]
        [DataRow("Orc_Legionnaire_(Crushbone)", "Orc Legionnaire", "https://p99.funcamp.net/Orc_Legionnaire_(Crushbone)")]
        public void MobPage_LinkGoesToThePageItCameFrom(string pageName, string mobName, string url)
        {
            var html = MobPage.Replace("\"Test_Gnoll\"", "\"" + pageName + "\"").Replace("> Test Gnoll<a rel", "> " + mobName + "<a rel");
            var model = ParseMob(html, mobName);
            Assert.AreEqual(mobName, model.Name);
            Assert.AreEqual(url, model.Url);
        }

        // MediaWiki adds "(page does not exist)" to the title of a link to a missing page.
        [TestMethod]
        public void MobPage_LootWithoutAPageKeepsItsItemName()
        {
            var html = MobPage.Replace(
                @"<a href=""/Rusty_Weapons"" title=""Rusty Weapons"">",
                @"<a href=""/index.php?title=Rusty_Weapons&amp;action=edit&amp;redlink=1"" class=""new"" title=""Rusty Weapons (page does not exist)"">");
            Assert.AreEqual("Rusty Weapons", ParseMob(html, "Test Gnoll").KnownLoot[0].Name);
        }

        [TestMethod]
        public void KeepUnshownStats_CarriesThemFromTheOldPage()
        {
            var old = "{{Velious Era}}{{Namedmobpage\r\n\r\n| name              = Test Gnoll\r\n| agro_radius       = 70\r\n| run_speed         = 1.25\r\n"
                + "\r\n| AC                = 1\r\n| mana_regen        = 5 | special = Summon\r\n}}\r\n";
            var renewed = FuncampWikiParser.KeepUnshownStats(old, FuncampWikiParser.Parse(MobPage, "Test Gnoll").Wikitext);
            // The next renewal replaces a page that is already in the new format.
            renewed = FuncampWikiParser.KeepUnshownStats(renewed, FuncampWikiParser.Parse(MobPage, "Test Gnoll").Wikitext);

            var model = new MobInfoViewModel { Results = renewed };
            Assert.AreEqual("70", model.AgroRadius);
            Assert.AreEqual("1.25", model.RunSpeed);
            Assert.AreEqual("5", model.ManaRegen);
            Assert.AreEqual("38", model.AC);
            CollectionAssert.AreEqual(new[] { "None" }, model.RelatedQuests.Select(a => a.Name).ToList());
        }

        [TestMethod]
        public void IsGoodReplacement_RejectsPagesThatLostTheirData()
        {
            var old = "{{Namedmobpage\r\n| name              = Test Gnoll\r\n| race              = Gnoll\r\n| class             = [[Warrior]]\r\n"
                + "| level             = 4 - 6\r\n\r\n| known_loot        = \r\n\r\n* {{:Gnoll Fang}}\r\n\r\n| factions          = \r\n* [[Sabertooths of Blackburrow]]\r\n}}";
            string Convert(string html) => FuncampWikiParser.Parse(html, "Test Gnoll").Wikitext;

            Assert.IsTrue(FuncampWikiParser.IsGoodReplacement(old, Convert(MobPage)));
            Assert.IsTrue(FuncampWikiParser.IsGoodReplacement(string.Empty, Convert(MobPage)));
            Assert.IsTrue(FuncampWikiParser.IsGoodReplacement(Convert(MobPage), Convert(MobPage)));

            Assert.IsFalse(FuncampWikiParser.IsGoodReplacement(old, string.Empty));
            Assert.IsFalse(FuncampWikiParser.IsGoodReplacement(old, Convert(MobPage.Replace("<b>Level:</b> 4-6", "<b>Level:</b>"))));
            Assert.IsFalse(FuncampWikiParser.IsGoodReplacement(old, Convert(MobPage.Replace("Known_Loot", "Drops"))));
            Assert.IsFalse(FuncampWikiParser.IsGoodReplacement(old, Convert(MobPage.Substring(0, MobPage.IndexOf("<b>Class:")))));
            Assert.IsFalse(FuncampWikiParser.IsGoodReplacement(string.Empty, Convert("<div id=\"mw-content-text\"><table class=\"mobStatsBox\"></table></div>")));

            // A mob without loot on the old page may still have none.
            var noLoot = "{{Namedmobpage\n| name = Test Gnoll\n| known_loot = \n* None\n| factions = \n* [[Sabertooths of Blackburrow]]\n}}";
            Assert.IsTrue(FuncampWikiParser.IsGoodReplacement(noLoot, Convert(MobPage.Replace("Known_Loot", "Drops"))));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("{{Namedmobpage\n| name = Test Gnoll\n| agro_radius      = \n| run_speed = \n}}")]
        public void KeepUnshownStats_NothingToKeep(string old)
        {
            var wikitext = FuncampWikiParser.Parse(MobPage, "Test Gnoll").Wikitext;
            Assert.AreEqual(wikitext, FuncampWikiParser.KeepUnshownStats(old, wikitext));
        }

        [TestMethod]
        public void PageTitles()
        {
            Assert.AreEqual("A_large_rat", FuncampWikiClient.ToPageTitle("a large rat"));
            Assert.AreEqual("Fippy_Darkpaw", FuncampWikiClient.ToPageTitle(" Fippy Darkpaw "));
            Assert.AreEqual("https://p99.funcamp.net/A_Di%60zok_Jannisary", FuncampWikiClient.ToUrl("a Di`zok Jannisary"));
            Assert.AreEqual("https://p99.funcamp.net/Orc_Legionnaire_(Crushbone)", FuncampWikiClient.ToUrl("Orc Legionnaire (Crushbone)"));
            Assert.AreEqual("https://p99.funcamp.net/Spell:_Lull", FuncampWikiClient.ToUrl("Spell: Lull"));
            Assert.AreEqual("https://p99.funcamp.net/Margy_O%60Koyle", FuncampWikiClient.ToUrl("Margy O`Koyle"));
            Assert.AreEqual("https://p99.funcamp.net/Guard_O%27Kelly", FuncampWikiClient.ToUrl("Guard O'Kelly"));
            Assert.AreEqual("https://p99.funcamp.net/images/Npc_fippy_darkpaw.png", FuncampWikiClient.ToImageUrl("Npc_fippy_darkpaw.png"));
        }

        [TestMethod]
        public void FullUrlLinksReadLikeShortOnes()
        {
            // Venril_Sathir and Quillmane are saved this way on the site.
            const string shortLink = "href=\"/";
            const string fullLink = "href=\"https://p99.funcamp.net/";
            var mob = FuncampWikiParser.Parse(MobPage, "Test Gnoll");
            StringAssert.Contains(mob.Wikitext, "{{:");
            Assert.AreEqual(mob.Wikitext, FuncampWikiParser.Parse(MobPage.Replace(shortLink, fullLink), "Test Gnoll").Wikitext);

            var titles = FuncampWikiParser.Parse(DisambiguationPage, "an ancient cyclops").DisambiguationTitles;
            Assert.AreNotEqual(0, titles.Count);
            CollectionAssert.AreEqual(titles, FuncampWikiParser.Parse(DisambiguationPage.Replace(shortLink, fullLink), "an ancient cyclops").DisambiguationTitles);
        }

        private static string MobPageWith(string beforeStats, string loot)
        {
            return "<div id=\"mw-content-text\">" + beforeStats + "<table class=\"mobStatsBox\"><tr><th>Emperor Crush</th></tr></table>"
                + "<h3><span id=\"Known_Loot\">Known Loot</span></h3>" + loot + "<h3><span id=\"Factions\">Factions</span></h3></div>";
        }

        [TestMethod]
        public void ListItemsWithoutClosingTagsStaySeparate()
        {
            var loot = "<ul>\n<li> <a href=\"/Rusty_Weapons\" title=\"Rusty Weapons\">Rusty Weapons</a>\n"
                + "<li> <a href=\"/Bronze_Weapons\" title=\"Bronze Weapons\">Bronze Weapons</a> <ul><li>nested</ul>\n"
                + "<li> <a href=\"/Dwarven_Ringmail_Tunic\" title=\"Dwarven Ringmail Tunic\">Dwarven Ringmail Tunic</a>\n</ul>";
            var wikitext = FuncampWikiParser.Parse(MobPageWith("", loot), "Emperor Crush").Wikitext;
            StringAssert.Contains(wikitext, "| known_loot = \n* {{:Rusty Weapons}}\n* {{:Bronze Weapons}}\nnested\n* {{:Dwarven Ringmail Tunic}}\n");
        }

        [TestMethod]
        public void LootListedUnderAnotherItemIsKept()
        {
            // Tavekalem: each symbol has the items it is turned in for under it.
            var loot = "<ul><li> <a href=\"/White_Symbol\" title=\"White Symbol\">White Symbol</a> <span class=\"drare\">(Uncommon)</span> <span class=\"ddb\">[1] 1x 100% (45%)</span>\n"
                + "<ul><li> <a href=\"/Boots_of_Deep_Thought\" title=\"Boots of Deep Thought\">Boots of Deep Thought</a></li><li> <a href=\"/Serrated_Dragon_Tooth\" title=\"Serrated Dragon Tooth\">Serrated Dragon Tooth</a></li></ul></li></ul>\n"
                + "<ul><li> <a href=\"/Poison_Symbol\" title=\"Poison Symbol\">Poison Symbol</a></li></ul>";
            var wikitext = FuncampWikiParser.Parse(MobPageWith("", loot), "Tavekalem").Wikitext;
            StringAssert.Contains(wikitext, "| known_loot = \n* {{:White Symbol}} (Uncommon)\n* {{:Boots of Deep Thought}}\n* {{:Serrated Dragon Tooth}}\n* {{:Poison Symbol}}\n");
        }

        [TestMethod]
        public void PetsStatsInsideTheMobsStatsAreLeftOut()
        {
            // Warlord Skargus
            var end = MobPage.IndexOf("</td></tr></table>");
            var pet = "<table class=\"petStatsBox\"><tr><th>Test Gnoll pet</th></tr><tr><td><b>Race:</b> Skeleton</td></tr><tr><td><b>Special:</b> None</td></tr></table>";
            var model = ParseMob(MobPage.Insert(end, pet), "Test Gnoll");
            Assert.AreEqual("Test Gnoll", model.Name);
            Assert.AreEqual("Gnoll", model.Race);
            CollectionAssert.AreEqual(new[] { "Summon", "Enrage", "Lava Breath" }, model.Specials.Select(a => a.Name).ToList());
            Assert.HasCount(4, model.KnownLoot);
        }

        [TestMethod]
        public void LinksSavedAsFilesReadLikeShortOnes()
        {
            // Venril_Sathir has href="Deadly_Lifetap.html".
            var html = MobPage.Replace("href=\"/Lava_Breath\"", "href=\"Lava_Breath.html\"").Replace("href=\"/Gnoll_Fang\"", "href=\"Gnoll_Fang.html#Drops\"");
            Assert.AreNotEqual(MobPage, html);
            Assert.AreEqual(FuncampWikiParser.Parse(MobPage, "Test Gnoll").Wikitext, FuncampWikiParser.Parse(html, "Test Gnoll").Wikitext);
        }

        [TestMethod]
        public void OnlyTheTemplatesOwnParenthesesAreRemoved()
        {
            var model = ParseMob(MobPage.Replace("(100%)", "(62% (83%?))").Replace("(2)</span>", "((600?))</span>"), "Test Gnoll");
            Assert.AreEqual("62% (83%?)", model.AttackSpeed);
            Assert.AreEqual("(600?)", model.HPRegen);
        }

        [TestMethod]
        public async Task Lookup_SharedNamesPageOffersTheMobWithoutAZone()
        {
            var shared = "<script>\"wgPageName\":\"An_undead_knight\"</script><div id=\"mw-content-text\"><a href=\"/An_undead_Knight\" title=\"An undead Knight\" class=\"mw-redirect\">x</a>"
                + "<a href=\"/An_Undead_Knight\" title=\"An Undead Knight\">An Undead Knight</a><a href=\"/An_undead_knight_(Butcherblock)\" title=\"An undead knight (Butcherblock)\">x</a></div>";
            var client = new FuncampWikiClient(new HttpClient(new FakeSite(("/An_undead_knight", shared), ("/An_Undead_Knight", MobPage.Replace("Test_Gnoll", "Plain")), ("/An_undead_knight_(Butcherblock)", MobPage.Replace("Test_Gnoll", "Butcherblock")))));
            Assert.AreEqual("Plain", (await client.LookupAsync("an undead knight", "soltemple")).PageName);
            Assert.AreEqual("Butcherblock", (await client.LookupAsync("an undead knight", "butcher")).PageName);
        }

        [TestMethod]
        public void PictureIsTheMobsAndNotAnIconAboveIt()
        {
            var images = "<a href=\"/File:Spellicon_T.png\" class=\"image\"><img /></a><a href=\"/File:Npc_gozzrem.png\" class=\"image\" title=\"Gozzrem\"><img /></a>";
            var wikitext = FuncampWikiParser.Parse(MobPageWith(images, ""), "Gozzrem").Wikitext;
            StringAssert.Contains(wikitext, "| imagefilename = Npc_gozzrem.png\n");
        }

        /// <summary>The app keeps one mob window, and the server answers with cached P99 pages as well as funcamp's.</summary>
        [TestMethod]
        public void OneWindowShowsP99AndFuncampPagesInTurn()
        {
            const string p99Page = "{{Namedmobpage\n\n| imagefilename     = npc_old.png\n\n| name              = Old Mob\n| race              = Wurm\n| level             = 66\n| agro_radius       = 300\n\n| known_loot = \n\n<ul><li> {{:Wurm Meat}} <span class='drare'>(Common)</span>\n</li></ul>\n\n| factions = \n\n* [[Yelinak]] <span class='profac'>(-30)</span>\n\n}}";
            var picture = MobPage.IndexOf("<span style=\"float:right\">");
            var funcampPage = FuncampWikiParser.Parse(MobPage.Remove(picture, MobPage.IndexOf("</span>", picture) - picture), "Test Gnoll").Wikitext;
            var window = new MobInfoViewModel();
            for (var i = 0; i < 2; i++)
            {
                window.Results = p99Page;
                Assert.AreEqual("Old Mob", window.Name);
                Assert.AreEqual("300", window.AgroRadius);
                Assert.AreEqual("https://p99.funcamp.net/Old_Mob", window.Url);
                Assert.AreEqual("https://p99.funcamp.net/images/Npc_old.png", window.ImageUrl);
                CollectionAssert.AreEqual(new[] { "Wurm Meat" }, window.KnownLoot.Select(a => a.Name).ToList());
                Assert.HasCount(0, window.OpposingFactions);

                window.Results = funcampPage;
                Assert.AreEqual("Test Gnoll", window.Name);
                Assert.AreEqual(string.Empty, window.AgroRadius);
                Assert.AreEqual("https://p99.funcamp.net/Test_Gnoll", window.Url);
                Assert.AreEqual(string.Empty, window.ImageUrl, "the mob before it has a picture, this one has none");
                Assert.HasCount(4, window.KnownLoot);
                Assert.HasCount(2, window.OpposingFactions);
            }
        }

        [TestMethod]
        public void SpecialNames()
        {
            Assert.AreEqual("Cazic Thule (God)", FuncampWikiClient.MapSpecialNames("Cazic Thule", null));
            Assert.AreEqual("Innoruuk (God)", FuncampWikiClient.MapSpecialNames("Innoruuk", "hateplane"));
            Assert.AreEqual("Bristlebane (God)", FuncampWikiClient.MapSpecialNames("Bristlebane", null));
            Assert.AreEqual("Snitch (PoM)", FuncampWikiClient.MapSpecialNames("Snitch", "mischiefplane"));
            Assert.AreEqual("Snitch", FuncampWikiClient.MapSpecialNames("Snitch", "qeynos"));
            Assert.AreEqual("a large rat", FuncampWikiClient.MapSpecialNames("a_large_rat", null));
        }

        [TestMethod]
        public async Task Lookup_FallsBackToTitleCase()
        {
            var site = new FakeSite(("/A_Faerie_Dragon", MobPage));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("a faerie dragon", null);
            Assert.IsTrue(result.Found);
            Assert.IsFalse(result.ZoneSpecific);
            CollectionAssert.AreEqual(new[] { "/A_faerie_dragon", "/A_Faerie_Dragon" }, site.Requested);
        }

        [DataTestMethod]
        [DataRow("a Burynai excavator", "/A_burynai_excavator")]
        [DataRow("a kunark rhino", "/A_Kunark_rhino")]
        [DataRow("avatar of dread", "/Avatar_of_Dread")]
        [DataRow("Icefang", "/IceFang")]
        [DataRow("Advisor Sh`Orok", "/Advisor_Sh%27Orok")]
        [DataRow("Sergeant C`Orm", "/Sergeant_C%60orm")]
        public async Task Lookup_FallsBackToTheWikisOwnSpelling(string name, string path)
        {
            var site = new FakeSite((path, MobPage));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync(name, null);
            Assert.IsTrue(result.Found);
            Assert.AreEqual(path, site.Requested.Last());
        }

        [TestMethod]
        public async Task Lookup_ErrorPageSavedByTheSiteIsNotFound()
        {
            // The site's copy of Karnor's_Castle is the wiki's own error page, served with status 200.
            var site = new FakeSite(("/Fippy_Darkpaw", "<h1>Sorry! This site is experiencing technical difficulties.</h1><p>Try waiting a few minutes and reloading.</p>"));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("Fippy Darkpaw", null);
            Assert.IsFalse(result.Found);
        }

        [TestMethod]
        public async Task Lookup_FirstLetterRuleNeedsOneRequest()
        {
            var site = new FakeSite(("/A_large_rat", MobPage));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("a large rat", null);
            Assert.IsTrue(result.Found);
            CollectionAssert.AreEqual(new[] { "/A_large_rat" }, site.Requested);
        }

        [TestMethod]
        public async Task Lookup_DisambiguationUsesZone()
        {
            var site = new FakeSite(("/An_ancient_cyclops", DisambiguationPage), ("/An_ancient_cyclops_(Southern_Ro)", MobPage));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("an ancient cyclops", "sro");
            Assert.IsTrue(result.Found);
            Assert.IsTrue(result.ZoneSpecific);
            CollectionAssert.AreEqual(new[] { "/An_ancient_cyclops", "/An_ancient_cyclops_(Southern_Ro)" }, site.Requested);
        }

        [TestMethod]
        public async Task Lookup_MissingPage()
        {
            var site = new FakeSite();
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("Not A Mob", null);
            Assert.IsFalse(result.Found);
            CollectionAssert.AreEqual(new[] { "/Not_A_Mob" }, site.Requested);
        }

        [TestMethod]
        public async Task Lookup_NonMobPageIsNotFound()
        {
            var site = new FakeSite(("/Qeynos", ZonePage));
            var result = await new FuncampWikiClient(new HttpClient(site)).LookupAsync("Qeynos", null);
            Assert.IsFalse(result.Found);
        }

        /// <summary>Serves the given paths with status 200 and everything else with 404.</summary>
        private sealed class FakeSite : HttpMessageHandler
        {
            private readonly Dictionary<string, string> pages;

            public FakeSite(params (string Path, string Html)[] pages)
            {
                this.pages = pages.ToDictionary(a => a.Path, a => a.Html, StringComparer.Ordinal);
            }

            public List<string> Requested { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var path = request.RequestUri.AbsolutePath;
                Requested.Add(path);
                return Task.FromResult(pages.TryGetValue(path, out var html)
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html) }
                    : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("not found") });
            }
        }
    }
}
