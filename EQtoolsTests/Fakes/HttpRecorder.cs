using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace EQtoolsTests.Fakes
{
    // Stands in for the pigparse server: keeps what the app sent, and answers with Reply.
    public class HttpRecorder : HttpMessageHandler
    {
        private readonly List<string> requests = new List<string>();

        public Func<HttpResponseMessage> Reply { get; set; } = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") };

        // The path and body of each request sent to this path.
        public List<string> RequestsTo(string path)
        {
            lock (requests)
            {
                return requests.Where(a => a.StartsWith(path, StringComparison.OrdinalIgnoreCase)).ToList();
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            lock (requests)
            {
                requests.Add($"{request.RequestUri.AbsolutePath} {body}");
            }
            return Reply();
        }
    }
}
