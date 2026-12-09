namespace LogHound.Core;

public class FailedRequestDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        ISet<int> codes,
        int threshold,
        TimeSpan window)
    {
        if (threshold < 1)
            throw new ArgumentOutOfRangeException(nameof(threshold));

        if (codes.Count == 0)
            return Array.Empty<Finding>();

        var findings = new List<Finding>();

        foreach (var group in entries.Where(entry => codes.Contains(entry.Status)).GroupBy(entry => entry.Ip))
        {
            var ordered = group.OrderBy(entry => entry.Time).ToArray();
            int first = 0;

            for (int last = 0; last < ordered.Length; last++)
            {
                while (first <= last && ordered[last].Time - ordered[first].Time > window)
                    first++;

                int count = last - first + 1;
                if (count >= threshold)
                {
                    findings.Add(new Finding
                    {
                        Ip = group.Key,
                        Count = count,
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
