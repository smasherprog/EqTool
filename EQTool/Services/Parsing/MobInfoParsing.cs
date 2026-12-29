using EQTool.ViewModels.MobInfoComponents;
using EQToolShared.P99Wiki;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace EQTool.Services.Parsing
{
    public static class MobInfoParsing
    {
        public static List<PricingUriViewModel> ParseKnownLoot(List<string> splits)
        {
            return ParseLoot("known_loot", splits).Select(x => new PricingUriViewModel
            {
                Name = x.Name,
                Url = x.Url,
            }).ToList();
        }

        private static List<TestUriViewModel> ParseLoot(string name, List<string> splits)
        {
            var ret = new List<TestUriViewModel>();
            var specials = StripHTML(GetValue(name, splits)).Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
            foreach (var item in specials.Where(a => !string.IsNullOrWhiteSpace(a)))
            {
                if (item.ToLower().Trim().Contains("casts:"))
                {
                    continue;
                }
                var indexof = item.IndexOf("{{");
                if (indexof != -1)
                {
                    var indexofend = item.IndexOf("}}");
                    if (indexofend != -1)
                    {
                        var model = new TestUriViewModel();
                        var diff = indexofend - (indexof + 3);
                        model.Name = item.Substring(indexof + 3, diff).Trim();
                        model.Url = FuncampWikiClient.ToUrl(model.Name);
                        ret.Add(model);
                    }
                }
                else
                {
                    indexof = item.IndexOf("[[");
                    if (indexof != -1)
                    {
                        var indexofend = item.IndexOf("|");
                        if (indexofend != -1)
                        {
                            var model = new TestUriViewModel();
                            var diff = indexofend - (indexof + 2);
                            model.Name = item.Substring(indexof + 2, diff).Trim();
                            model.Url = FuncampWikiClient.ToUrl(model.Name);
                            ret.Add(model);
                        }
                        else
                        {
                            indexofend = item.IndexOf("]]");
                            if (indexofend != -1)
                            {
                                var model = new TestUriViewModel();
                                var diff = indexofend - (indexof + 2);
                                model.Name = item.Substring(indexof + 2, diff).Trim();
                                model.Url = FuncampWikiClient.ToUrl(model.Name);
                                model.Name += " " + item.Substring(indexofend + 2);
                                ret.Add(model);
                            }
                        }
                    }
                    else
                    {
                        ret.Add(new TestUriViewModel
                        {
                            Url = string.Empty,
                            Name = item
                        });
                    }
                }
            }

            return ret;
        }

        private static List<TestUriViewModel> Parse(string name, List<string> splits)
        {
            var ret = new List<TestUriViewModel>();
            var specials = StripHTML(GetValue(name, splits)).Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
            var specialcopy = new List<string>();
            foreach (var item in specials)
            {
                // Not at a comma inside a link: "[[Talisen, Bow of the Trailblazer]]".
                var s = Regex.Split(item, @",(?![^\[\]{}]*(?:\]\]|\}\}))");
                specialcopy.AddRange(s.Select(x => x.Trim()).Where(a => !string.IsNullOrWhiteSpace(a)));
            }

            foreach (var item in specialcopy.Where(a => !string.IsNullOrWhiteSpace(a)))
            {
                if (item.ToLower().Trim().Contains("casts:"))
                {
                    continue;
                }
                var indexof = item.IndexOf("{{");
                if (indexof != -1)
                {
                    var indexofend = item.IndexOf("}}");
                    if (indexofend != -1)
                    {
                        var model = new TestUriViewModel();
                        var diff = indexofend - (indexof + 3);
                        model.Name = item.Substring(indexof + 3, diff).Trim();
                        model.Url = FuncampWikiClient.ToUrl(model.Name);
                        ret.Add(model);
                    }
                }
                else
                {
                    indexof = item.IndexOf("[[");
                    if (indexof != -1)
                    {
                        var indexofend = item.IndexOf("(Faction)");
                        if (indexofend != -1)
                        {
                            var model = new TestUriViewModel();
                            var diff = indexofend - (indexof + 2);
                            model.Name = item.Substring(indexof + 2, diff).Trim();
                            // Without "(Faction)", "Trakanon (Faction)" would open the dragon's page.
                            model.Url = FuncampWikiClient.ToUrl(model.Name + " (Faction)");
                            indexofend = item.IndexOf("]]");
                            if (indexofend != -1)
                            {
                                model.Name += item.Substring(indexofend + 2);
                            }
                            ret.Add(model);
                        }
                        else
                        {
                            indexofend = item.IndexOf("|");
                            if (indexofend != -1)
                            {
                                var model = new TestUriViewModel();
                                var diff = indexofend - (indexof + 2);
                                model.Name = item.Substring(indexof + 2, diff).Trim();
                                model.Url = FuncampWikiClient.ToUrl(model.Name);
                                ret.Add(model);
                            }
                            else
                            {
                                indexofend = item.IndexOf("]]");
                                if (indexofend != -1)
                                {
                                    var model = new TestUriViewModel();
                                    var diff = indexofend - (indexof + 2);
                                    model.Name = item.Substring(indexof + 2, diff).Trim();
                                    model.Url = FuncampWikiClient.ToUrl(model.Name);
                                    model.Name += " " + item.Substring(indexofend + 2);
                                    ret.Add(model);
                                }
                            }
                        }
                    }
                    else
                    {
                        ret.Add(new TestUriViewModel
                        {
                            Url = string.Empty,
                            Name = item
                        });
                    }
                }
            }

            return ret;
        }

        public static List<TestUriViewModel> ParseSpecials(List<string> splits)
        {
            return Parse("special", splits);
        }

        public static List<TestUriViewModel> ParseFactions(List<string> splits)
        {
            return Parse("factions", splits);
        }
        public static List<TestUriViewModel> ParseOpposingFactions(List<string> splits)
        {
            return Parse("opposing_factions", splits);
        }
        public static List<TestUriViewModel> ParseRelatedQuests(List<string> splits)
        {
            return Parse("related_quests", splits);
        }

        public static string StripHTML(string input)
        {
            return Regex.Replace(input, "<.*?>", string.Empty);
        }

        private static string GetValue(string propname, List<string> lines)
        {
            var ret = lines.FirstOrDefault(a => a.StartsWith(propname));
            if (string.IsNullOrWhiteSpace(ret))
            {
                return string.Empty;
            }
            var index = ret.IndexOf('=');
            return index != -1 ? ret.Substring(index + 1).Trim() : string.Empty;
        }
    }
}
