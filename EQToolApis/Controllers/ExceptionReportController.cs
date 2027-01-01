using EQToolApis.DB;
using EQToolShared.Enums;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace EQToolApis.Controllers
{
    public class ExceptionRequest
    {
        [MaxLength(24), Required]
        public string? Version { get; set; }
        public string? Message { get; set; }
        public EventType? EventType { get; set; }
        public BuildType? BuildType { get; set; }
        public Servers? Server { get; set; }
    }

    [ApiExplorerSettings(IgnoreApi = true)]
    public class ExceptionReportController : ControllerBase
    {
        private const int MonthsOfVersionsToRecord = 6;
        private readonly EQToolContext dbcontext;
        private readonly List<string> allowedprefix = ["P99", "Linux", "Beta"];
        public ExceptionReportController(EQToolContext dbcontext)
        {
            this.dbcontext = dbcontext;
        }

        [Route("api/eqtool/exception"), HttpPost]
        public void Update([FromBody] ExceptionRequest model)
        {
            // Older versions also report starting up and opening windows, always without a message. Those are not
            // errors and are not stored. Their failed updates are, under a type of their own.
            if (model?.Version != null && allowedprefix.Any(model.Version.Contains)
                && (model.EventType is null or EventType.Error or EventType.Update)
                && !string.IsNullOrWhiteSpace(model.Message)
                && IsRecentBuild(model.Version, DateTime.UtcNow))
            {
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
                _ = dbcontext.EqToolExceptions.Add(new DB.Models.EqToolException
                {
                    Exception = model.Message,
                    Version = model.Version,
                    DateCreated = DateTime.UtcNow,
                    EventType = model.EventType,
                    IpAddress = ip,
                    BuildType = model.BuildType,
                    Server = model.Server
                });
                _ = dbcontext.SaveChanges();
            }
        }

        /// <summary>
        /// Whether a version was built in the last few months. azure-pipelines.yml puts the UTC build date in it:
        /// "P995.26.1219.1" is from 2026-12-19. Local and test builds are 1.0.0.0, which has no date, so never recent.
        /// </summary>
        private static bool IsRecentBuild(string version, DateTime now)
        {
            var parts = version.Split('.');
            if (parts.Length != 4)
            {
                return false;
            }

            // The month and day are not padded, so 129 is both January 29 and December 9. Looking for a recent day that
            // gives the same digits avoids having to choose, and never drops a version that could be recent.
            var builtOn = $"{parts[1]}.{parts[2]}";
            var oldest = now.Date.AddMonths(-MonthsOfVersionsToRecord);
            for (var day = now.Date; day >= oldest; day = day.AddDays(-1))
            {
                if (day.ToString("yy.Md", CultureInfo.InvariantCulture) == builtOn)
                {
                    return true;
                }
            }
            return false;
        }
    }
}