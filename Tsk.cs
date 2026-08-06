using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace TskLib;

public static class Tsk
{
    public static TskDocument Read(string filePath)
    {
        if(!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "TSK file not found.",
                filePath
            );
        }

        string content = File.ReadAllText(filePath);

        return TskParser.Parse(content);
    }

    public static async Task<TskDocument> ReadAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "TSK file not found.",
                filePath
            );
        }

        string content = await File.ReadAllTextAsync(filePath);

        return TskParser.Parse(content);
    }

    public static async Task WriteAsync(string filePath, TskDocument document)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BEGIN");
        sb.AppendLine();

        foreach (var message in document.Messages)
        {
            foreach (var kvp in message)
            {
                sb.AppendLine($"{kvp.Key}:{kvp.Value}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("END");
        await File.WriteAllTextAsync(filePath, sb.ToString());
    }

    public static void Insert(string filePath, Dictionary<string, object> message)
    {
        TskInsert.Insert(filePath, message);
    }

    public static void Create(string filePath)
    {
        File.WriteAllLines(
            filePath, new[] { "BEGIN", "", "END" }
        );
    }

    public static async Task CreateAsync(string filePath)
    {
        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await File.WriteAllLinesAsync(
            filePath,
            new[]
            {
                "BEGIN",
                "",
                "END"
            }
        );
    }

    public static Task InsertAsync(string filePath, Dictionary<string, object> message)
    {
        return TskInsert.InsertAsync(filePath, message);
    }

    public static void Convert(string filePath, string outputFolder) {
        TskConverter.Convert(filePath, outputFolder);
    }

    public static async Task TskRepairAsync(string filePath)
    {
        await TskRepair.RepairAsync(filePath);
    }
}
