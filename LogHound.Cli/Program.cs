using System.Text.Json;
using LogHound.Core;

if (args.Length == 0)
{
    Console.Error.WriteLine("Укажите путь к файлу первым аргументом.");
    return 1;
}

string mode = "failed";
string format = "text";
string codesText = "401";
int threshold = 5;
int window = 60;
string? reportPath = null;

for (int i = 1; i < args.Length; i += 2)
{
    string option = args[i];
    if (i + 1 >= args.Length)
    {
        Console.Error.WriteLine($"Укажите значение параметра {option}.");
        return 1;
    }

    string value = args[i + 1];
    switch (option)
    {
        case "--mode":
            if (value is not ("failed" or "scan"))
            {
                Console.Error.WriteLine("Значение --mode должно быть failed или scan.");
                return 1;
            }
            mode = value;
            break;

        case "--format":
            if (value is not ("text" or "json"))
            {
                Console.Error.WriteLine("Значение --format должно быть text или json.");
                return 1;
            }
            format = value;
            break;

        case "--codes":
            codesText = value;
            break;

        case "--threshold":
            if (!int.TryParse(value, out threshold) || threshold < 1)
            {
                Console.Error.WriteLine("Значение --threshold должно быть целым числом не меньше 1.");
                return 1;
            }
            break;

        case "--window":
            if (!int.TryParse(value, out window))
            {
                Console.Error.WriteLine("Значение --window должно быть целым числом секунд.");
                return 1;
            }
            break;

        case "--report":
            reportPath = value;
            break;

        default:
            Console.Error.WriteLine($"Неизвестный параметр: {option}");
            return 1;
    }
}

var codes = new HashSet<int>();
if (mode == "failed")
{
    foreach (string codeText in codesText.Split(','))
    {
        if (!int.TryParse(codeText, out int code))
        {
            Console.Error.WriteLine("Значение --codes должно содержать целые числа через запятую.");
            return 1;
        }

        codes.Add(code);
    }
}

string filePath = args[0];
if (!File.Exists(filePath))
{
    Console.Error.WriteLine($"Файл не найден: {filePath}");
    return 1;
}

int totalLines = 0;
var entries = new List<LogEntry>();

try
{
    foreach (string line in File.ReadLines(filePath))
    {
        totalLines++;

        LogEntry? entry = LogParser.Parse(line);
        if (entry != null)
            entries.Add(entry);
    }
}
catch (IOException)
{
    Console.Error.WriteLine($"Не удалось прочитать файл: {filePath}");
    return 1;
}
catch (UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Нет доступа к файлу: {filePath}");
    return 1;
}

var timeWindow = TimeSpan.FromSeconds(window);
var findings = mode == "scan"
    ? new ScanDetector().Detect(entries, threshold, timeWindow)
    : new FailedRequestDetector().Detect(entries, codes, threshold, timeWindow);

if (format == "json")
{
    var options = new JsonSerializerOptions
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    Console.WriteLine(JsonSerializer.Serialize(findings, options));
}
else
{
    Console.WriteLine($"Всего строк: {totalLines}");
    Console.WriteLine($"Разобрано: {entries.Count}");
    Console.WriteLine($"Не разобрано: {totalLines - entries.Count}");
    Console.WriteLine();

    if (findings.Count == 0)
    {
        Console.WriteLine("Подозрительной активности не найдено");
    }
    else
    {
        Console.WriteLine("IP\tCount\tFirst\tLast");
        foreach (Finding finding in findings)
            Console.WriteLine($"{finding.Ip}\t{finding.Count}\t{finding.First:O}\t{finding.Last:O}");
    }
}

if (reportPath != null)
{
    try
    {
        using var writer = new StreamWriter(reportPath);
        writer.WriteLine("ip,count,first,last");
        foreach (Finding finding in findings)
            writer.WriteLine(FormattableString.Invariant(
                $"{finding.Ip},{finding.Count},{finding.First:O},{finding.Last:O}"));
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException)
    {
        Console.Error.WriteLine($"Не удалось записать отчёт: {reportPath}");
        return 1;
    }
}

return 0;
