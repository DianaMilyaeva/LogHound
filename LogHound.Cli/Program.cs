using LogHound.Core;

if (args.Length == 0)
{
    Console.Error.WriteLine("Укажите путь к файлу первым аргументом.");
    return 1;
}

string filePath = args[0];
if (!File.Exists(filePath))
{
    Console.Error.WriteLine($"Файл не найден: {filePath}");
    return 1;
}

int totalLines = 0;
int parsedLines = 0;

try
{
    foreach (string line in File.ReadLines(filePath))
    {
        totalLines++;

        if (LogParser.Parse(line) != null)
            parsedLines++;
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

Console.WriteLine($"Всего строк: {totalLines}");
Console.WriteLine($"Разобрано: {parsedLines}");
Console.WriteLine($"Не разобрано: {totalLines - parsedLines}");
Console.WriteLine();

return 0;
