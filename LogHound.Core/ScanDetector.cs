namespace LogHound.Core;

public class ScanDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        int threshold,
        TimeSpan window)
    {
        if (threshold < 1)
            throw new ArgumentOutOfRangeException(nameof(threshold));

        var findings = new List<Finding>();

        foreach (var group in entries.Where(entry => entry.Status == 404).GroupBy(entry => entry.Ip))
        {
            var ordered = group.OrderBy(entry => entry.Time).ToArray();
            var pathCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int first = 0;

            for (int last = 0; last < ordered.Length; last++)
            {
                string path = ordered[last].Path;
                pathCounts[path] = pathCounts.GetValueOrDefault(path) + 1;

                while (first <= last && ordered[last].Time - ordered[first].Time > window)
                {
                    string expiredPath = ordered[first].Path;
                    if (--pathCounts[expiredPath] == 0)
                        pathCounts.Remove(expiredPath);
                    first++;
                }

                if (pathCounts.Count >= threshold)
                {
                    findings.Add(new Finding
                    {
                        Ip = group.Key,
                        Count = pathCounts.Count,
                        First = ordered[first].Time,
                        Last = ordered[last].Time
                    });
                    break;
                }
            }
        }

        return findings;
    }
}
