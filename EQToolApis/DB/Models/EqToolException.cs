using EQToolShared.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace EQToolApis.DB.Models
{
    // the home page counts each server's distinct addresses for the last hour, so this covers that query
    [PrimaryKey(nameof(Id)), Index(nameof(Server), nameof(DateCreated), nameof(IpAddress))]
    public class EqToolException
    {
        public int Id { get; set; }

        public string? Exception { get; set; }

        [MaxLength(24)]
        public string? Version { get; set; }

        [MaxLength(24)]
        public string? IpAddress { get; set; }

        public Servers? Server { get; set; }

        public DateTime DateCreated { get; set; }

        public EventType? EventType { get; set; }
        public BuildType? BuildType { get; set; }
    }
}