using EQToolShared.Enums;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace EQTool.Services
{
    public class LoggingService
    {
        private readonly HttpClient httpclient = new HttpClient();

        /// <summary>Reports an error to the pigparse site. Only errors are sent, not what the player does.</summary>
        public void LogError(string message, Servers? server)
        {
            Task.Factory.StartNew(() =>
            {
                var build = BuildType.Release;
#if TEST
            return;
#elif DEBUG
                build = BuildType.Debug;
#elif BETA
            build = BuildType.Beta; 
#endif
                try
                {
                    var msg = new App.ExceptionRequest
                    {
                        Version = App.Version,
                        Message = message,
                        EventType = EventType.Error,
                        BuildType = build,
                        Server = server
                    };
                    var msagasjson = Newtonsoft.Json.JsonConvert.SerializeObject(msg);
                    var content = new StringContent(msagasjson, Encoding.UTF8, "application/json");
                    var result = httpclient.PostAsync("https://pigparse.azurewebsites.net/api/eqtool/exception", content).Result;
                }
                catch { }
            });
        }
    }
}
