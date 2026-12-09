using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

static void WriteLogLine(StreamWriter writer, string ip, string method, string path, int status, DateTimeOffset time)
{
    string dateStr = time.ToString("dd/MMM/yyyy:HH:mm:ss zzz", CultureInfo.InvariantCulture);
    int size = Random.Shared.Next(100, 5000);
    writer.WriteLine($"{ip} - - [{dateStr}] \"{method} {path} HTTP/1.1\" {status} {size}");
}

if (args.Length < 2)
{
    Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <количество_строк> [seed]");
    return 1;
}
string filePath = args[0];
if (!int.TryParse(args[1], out int linesCount) || linesCount < 0)
{
    Console.Error.WriteLine("Ошибка: Количество строк должно быть целым неотрицательным числом.");
    return 1;
}
int? seed = null;
if (args.Length >= 3)
{
    if (!int.TryParse(args[2], out int parsedSeed))
    {
        Console.Error.WriteLine("Ошибка: Seed должен быть целым числом.");
        return 1;
    }
    seed = parsedSeed;
}

Random random = seed.HasValue ? new Random(seed.Value) : new Random();
var ips = Enumerable.Range(1, 25).Select(i => $"192.168.1.{i}").ToList();
var paths = new[] { "/index.html", "/login", "/about", "/api/data", "/images/logo.png", "/admin" };
var methods = new[] { "GET", "POST" };
DateTimeOffset currentTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(3));
try
{
    using var writer = new StreamWriter(filePath);
    string attackerIp = ips[random.Next(ips.Count)];
    int attackLineIndex = random.Next(Math.Max(1, linesCount / 2), linesCount); 
    bool attackGenerated = false;
    for (int i = 0; i < linesCount; i++)
    {
        if (i == attackLineIndex && linesCount >= 8)
        {
            int attackRequests = random.Next(8, 12); 
            for (int j = 0; j < attackRequests; j++)
            {
                currentTime = currentTime.AddSeconds(random.NextDouble() * 1.0); // разброс в пределах 10 секунд
                WriteLogLine(writer, attackerIp, "POST", "/login", 401, currentTime);
                i++;
            }
            attackGenerated = true;
            i--; 
            continue;
        }
        currentTime = currentTime.AddSeconds(random.Next(1, 60)); 
        string ip = ips[random.Next(ips.Count)];
        string path = paths[random.Next(paths.Length)];
        string method = methods[random.Next(methods.Length)];
        int status = random.Next(100) < 80 ? 200 : random.Next(400, 500);
        WriteLogLine(writer, ip, method, path, status, currentTime);
    }
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Ошибка записи файла: {ex.Message}");
    return 1;
}
return 0;