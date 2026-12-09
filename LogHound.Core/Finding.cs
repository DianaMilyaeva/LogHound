namespace LogHound.Core;

public class Finding
{
    public string Ip = string.Empty;
    public int Count;
    public DateTimeOffset First;
    public DateTimeOffset Last;
}
