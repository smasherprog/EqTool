using System;

namespace EQToolShared.Discord
{
    public class Message
    {
        public long id { get; set; }
        public DateTimeOffset timestamp { get; set; }
        public string Text => string.IsNullOrWhiteSpace(content) ? string.Empty : content.Trim(new char[] { '\n', '`' });
        public string content { get; set; } = string.Empty;
    }
}
