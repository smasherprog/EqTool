using EQTool.ViewModels;
using EQToolShared.APIModels.ItemControllerModels;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;

namespace EQTool.Services
{
    public class WikiApi
    {
        private readonly ActivePlayer activePlayer;
        public WikiApi(ActivePlayer activePlayer)
        {
            this.activePlayer = activePlayer;
        }

        public string GetData(string name)
        {
            var currentzone = activePlayer?.Player?.Zone;
            try
            {
                var url = $"https://pigparse.azurewebsites.net/api/item/wiki";
                var json = JsonConvert.SerializeObject(new P99WikiLookup
                {
                    Name = name,
                    Zone = currentzone
                });
                var data = new StringContent(json, Encoding.UTF8, "application/json");
                var res = App.httpclient.PostAsync(url, data).Result;
                if (res.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var response = res.Content.ReadAsStringAsync().Result;
                    return response;
                }
            }
            catch
            {
            }

            return string.Empty;
        }
    }
}
