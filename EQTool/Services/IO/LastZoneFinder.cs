using EQTool.Services.Parsing;
using System;
using System.IO;
using System.Text;

namespace EQTool.Services.IO
{
    // Finds the zone a character is in from the last line of its log that names one. The log is
    // only followed from the moment pigparse starts, which can be long after the character zoned in.
    public static class LastZoneFinder
    {
        private const int ChunkBytes = 256 * 1024;

        // The zone's short name, or null when the log doesn't say.
        public static string Find(string filepath)
        {
            try
            {
                using (var stream = new FileStream(filepath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    // read backward, since the line is usually near the end
                    var end = stream.Length;
                    var restOfLine = string.Empty;
                    while (end > 0)
                    {
                        var start = Math.Max(0, end - ChunkBytes);
                        var bytes = new byte[end - start];
                        _ = stream.Seek(start, SeekOrigin.Begin);
                        stream.ReadExactly(bytes);

                        // the first line may have begun in the chunk before this one
                        var lines = (Encoding.UTF8.GetString(bytes) + restOfLine).Split('\n');
                        for (var i = lines.Length - 1; i >= (start == 0 ? 0 : 1); i--)
                        {
                            var zone = GetZone(lines[i]);
                            if (!string.IsNullOrWhiteSpace(zone))
                            {
                                return zone;
                            }
                        }
                        restOfLine = lines[0];
                        end = start;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // the zone is learned the next time the log names it
            }
            return null;
        }

        // the message follows the timestamp: "[Fri Jan 01 08:56:52 2027] "
        private static string GetZone(string line)
        {
            return line.Length > 27 && line[0] == '[' ? YouZonedParser.GetShortName(line.Substring(27).Trim()) : null;
        }
    }
}
