using EQToolApis.DB;
using EQToolApis.DB.Models;
using EQToolShared;
using System.Globalization;
using System.Web;

namespace EQToolApis.Services
{
    public class P99WikiApi
    {
        private static readonly HttpClient httpclient = new();
        static P99WikiApi()
        {
            httpclient.DefaultRequestHeaders.Add("User-Agent", "request");
        }
        private readonly EQToolContext toolContext;
        public P99WikiApi(EQToolContext toolContext)
        {
            this.toolContext = toolContext;
        }
        public string GetData(string name, string zone)
        {
            name = name?.Trim() ?? string.Empty;
            zone = zone?.Trim() ?? null;

            if (!string.IsNullOrWhiteSpace(zone) && !Zones.ZoneNames.Any(b => string.Equals(b, zone, StringComparison.OrdinalIgnoreCase)))
            {
                return string.Empty;
            }

            var cleanname = name.Replace('_', ' ');
            name = name.Replace(' ', '_');
            if (!MasterNPCList.NPCs.Contains(cleanname) && !MasterItemList.ItemsFastLoopup.Contains(cleanname))
            {
                return string.Empty;
            }

            if (name == "Snitch" && zone == "mischiefplane")
            {
                name = "Snitch_(PoM)";
            }
            else if (name == "Cazic Thule")
            {
                name = "Cazic_Thule_(God)";
            }
            else if (name == "Innoruuk")
            {
                name = "Innoruuk_(God)";
            }
            else if (name == "Bristlebane")
            {
                name = "Bristlebane_(God)";
            }

            try
            {
                var data = toolContext.P99WikiByNames.FirstOrDefault(a => a.Name == cleanname && a.ZoneName == null);
                if (data != null)
                {
                    return data.Data;
                }
                name = HttpUtility.UrlEncode(name);
                var url = $"https://wiki.project1999.com/{name}?action=raw";
                var res = httpclient.GetAsync(url).Result;
                if (res.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var response = res.Content.ReadAsStringAsync().Result;
                    if (response.StartsWith("#REDIRECT"))
                    {
                        name = response.Replace("#REDIRECT", string.Empty)?.Replace("[[:", string.Empty)?.Replace("[[", string.Empty)?.Replace("]]", string.Empty)?.Trim();
                        name = HttpUtility.UrlEncode(name.Replace(' ', '_'));
                        url = $"https://wiki.project1999.com/{name}?action=raw";
                        res = httpclient.GetAsync(url).Result;
                        if (res.StatusCode == System.Net.HttpStatusCode.OK)
                        {
                            var stringres = res.Content.ReadAsStringAsync().Result;
                            cleanname = name.Replace('_', ' ');
                            data = toolContext.P99WikiByNames.FirstOrDefault(a => a.Name == cleanname);
                            if (data != null)
                            {
                                return data.Data;
                            }
                            _ = toolContext.Add(new P99WikiByName
                            {
                                Name = cleanname,
                                ZoneName = null,
                                Data = stringres
                            });
                            _ = toolContext.SaveChanges();
                            return stringres;
                        }
                    }
                    else if (response.StartsWith("Disambig"))
                    {
                        name = WikiDisambig.FindPage(response, zone);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            name = HttpUtility.UrlEncode(name.Replace(' ', '_'));
                            url = $"https://wiki.project1999.com/{name}?action=raw";
                            res = httpclient.GetAsync(url).Result;
                            if (res.StatusCode == System.Net.HttpStatusCode.OK)
                            {
                                var stringres = res.Content.ReadAsStringAsync().Result;
                                cleanname = name.Replace('_', ' ');
                                data = toolContext.P99WikiByNames.FirstOrDefault(a => a.Name == cleanname && a.ZoneName == zone);
                                if (data != null)
                                {
                                    return data.Data;
                                }
                                _ = toolContext.Add(new P99WikiByName
                                {
                                    Name = cleanname,
                                    ZoneName = zone,
                                    Data = stringres
                                });
                                _ = toolContext.SaveChanges();
                                return stringres;
                            }
                        }
                    }
                    else
                    {
                        var stringres = res.Content.ReadAsStringAsync().Result;
                        data = toolContext.P99WikiByNames.FirstOrDefault(a => a.Name == cleanname);
                        if (data != null)
                        {
                            return data.Data;
                        }
                        _ = toolContext.Add(new P99WikiByName
                        {
                            Name = cleanname,
                            ZoneName = null,
                            Data = stringres
                        });
                        _ = toolContext.SaveChanges();
                        return stringres;
                    }
                }
                else if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    var textInfo = new CultureInfo("en-US", false).TextInfo;
                    name = HttpUtility.UrlEncode(textInfo.ToTitleCase(name).Replace(' ', '_'));
                    url = $"https://wiki.project1999.com/{name}?action=raw";
                    res = httpclient.GetAsync(url).Result;
                    if (res.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var stringres = res.Content.ReadAsStringAsync().Result;
                        cleanname = name.Replace('_', ' ');
                        data = toolContext.P99WikiByNames.FirstOrDefault(a => a.Name == cleanname);
                        if (data != null)
                        {
                            return data.Data;
                        }
                        _ = toolContext.Add(new P99WikiByName
                        {
                            Name = name,
                            ZoneName = null,
                            Data = stringres
                        });
                        _ = toolContext.SaveChanges();
                        return stringres;
                    }
                }
            }
            catch (Exception e)
            {
                var msg = $"Zone: {name} ";
                return e.Message;
            }

            return string.Empty;
        }
    }
}
