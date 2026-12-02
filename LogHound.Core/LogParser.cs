using System.Globalization;
using System.Net;

namespace LogHound.Core;

public static class LogParser
{
    public static LogEntry? Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || line.Any(char.IsControl))
            return null;

        string[] parts = line.Split(' ');
        if (parts.Length != 10)
            return null;

        foreach (string part in parts)
        {
            if (part.Length == 0 || part.Any(char.IsWhiteSpace))
                return null;
        }

        if (parts[1] != "-" || parts[2] != "-")
            return null;

        string ip = parts[0];
        string date = parts[3];
        string offset = parts[4];
        string method = parts[5];
        string path = parts[6];
        string protocol = parts[7];
        string statusText = parts[8];
        string size = parts[9];

        if (!date.StartsWith('[') || !offset.EndsWith(']'))
            return null;

        if (method.Length < 2 || !method.StartsWith('"')
            || protocol.Length < 2 || !protocol.EndsWith('"')
            || line.Count(c => c == '"') != 2)
        {
            return null;
        }

        if (!IPAddress.TryParse(ip, out _))
            return null;

        string dateTime = date[1..] + " " + offset[..^1];
        if (!DateTimeOffset.TryParseExact(
            dateTime,
            "dd/MMM/yyyy:HH:mm:ss zzz",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var time))
        {
            return null;
        }

        if (!int.TryParse(statusText, NumberStyles.None, CultureInfo.InvariantCulture, out int status))
            return null;

        if (!size.All(char.IsDigit))
            return null;

        return new LogEntry
        {
            Ip = ip,
            Time = time,
            Method = method[1..],
            Path = path,
            Status = status
        };
    }
}
