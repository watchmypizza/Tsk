using System.Text;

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

        foreach (var ticket in document.Tickets)
        {
            foreach (var message in ticket.Messages)
            {
                sb.AppendLine($"UserId:{message.UserId}");
                sb.AppendLine($"Username:{message.Username}");
                sb.AppendLine($"Content:{message.Content}");
                sb.AppendLine($"Timestamp:{message.Timestamp}");
                sb.AppendLine();
            }
        }

        sb.AppendLine("END");

        await File.WriteAllTextAsync(
            filePath,
            sb.ToString()
        );
    }

    public static void Insert(string filePath, TskMessage message)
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

    public static Task InsertAsync(string filePath, TskMessage message)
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
