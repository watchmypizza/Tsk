using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace TskLib;

public static class Tsk
{
    public static TskDocument Read(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("TSK file not found.", filePath);

        return TskParser.Parse(
            File.ReadAllText(filePath)
        );
    }

    public static async Task<TskDocument> ReadAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("TSK file not found.", filePath);

        string content = await File.ReadAllTextAsync(filePath);

        return TskParser.Parse(content);
    }

    public static void Write(
        string filePath,
        TskDocument document)
    {
        File.WriteAllText(
            filePath,
            Serialize(document)
        );
    }

    public static async Task WriteAsync(
        string filePath,
        TskDocument document)
    {
        await File.WriteAllTextAsync(
            filePath,
            Serialize(document)
        );
    }

    private static string Serialize(TskDocument document)
    {
        var sb = new StringBuilder();

        sb.AppendLine("BEGIN");
        sb.AppendLine();

        foreach (var message in document.Messages)
        {
            foreach (var kvp in message)
            {
                SerializeField(sb, kvp.Key, kvp.Value);
            }

            sb.AppendLine();
        }

        sb.AppendLine("END");

        return sb.ToString();
    }

    private static void SerializeField(
        StringBuilder sb,
        string key,
        object? value)
    {
        if (value is string str)
        {
            sb.AppendLine($"{key}:\"\"\"");

            sb.AppendLine(
                TskEscape.EscapeString(str)
            );

            sb.AppendLine("\"\"\"");
        }
        else
        {
            sb.AppendLine($"{key}:{value}");
        }
    }

    public static void Insert(
        string filePath,
        Dictionary<string, object> message)
    {
        TskInsert.Insert(filePath, message);
    }

    public static Task InsertAsync(
        string filePath,
        Dictionary<string, object> message)
    {
        return TskInsert.InsertAsync(filePath, message);
    }

    public static void Create(string filePath)
    {
        File.WriteAllLines(
            filePath,
            ["BEGIN", "", "END"]
        );
    }

    public static async Task CreateAsync(string filePath)
    {
        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await File.WriteAllLinesAsync(
            filePath,
            ["BEGIN", "", "END"]
        );
    }

    public static void Convert(
        string filePath,
        string outputFolder)
    {
        TskConverter.Convert(filePath, outputFolder);
    }

    public static async Task TskRepairAsync(string filePath)
    {
        await TskRepair.RepairAsync(filePath);
    }
}
