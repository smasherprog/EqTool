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
        public void Disambiguation_SameRulesAsWikitextVersion()
        {
            var titles = new[] { "Orc Legionnaire (Crushbone)", "Orc Legionnaire (Deathfist)" };
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, "Crushbone"));
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, "crushbone"));
            Assert.AreEqual("Orc Legionnaire (Crushbone)", WikiDisambiguation.Choose(titles, null));
            Assert.AreEqual("Orc Legionnaire (Deathfist)", WikiDisambiguation.Choose(titles, "oasis"));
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
