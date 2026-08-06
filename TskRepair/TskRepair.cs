using System.Globalization;
 
namespace TskLib
{
    public sealed class TskRepairResult
    {
        public required string FilePath { get; init; }
        public required bool WasBroken { get; init; }
        public required int MessagesRecovered { get; init; }
        public string? BackupPath { get; init; }
    }

    public static class TskRepair
    {
        public static async Task<TskRepairResult> RepairAsync(string filePath)
        {
            string text = await File.ReadAllTextAsync(filePath);
 
            try
            {
                TskParser.Parse(text);
 
                return new TskRepairResult
                {
                    FilePath = filePath,
                    WasBroken = false,
                    MessagesRecovered = 0
                };
            }
            catch (TskParseException)
            {
                // Fall through to lenient recovery below.
            }
 
            var lines = text.Split(
                new[] { "\r\n", "\n", "\r" },
                StringSplitOptions.None
            );
 
            var recovered = new List<TskMessage>();
 
            int idx = 0;
 
            while (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                idx++;
 
            if (idx < lines.Length && lines[idx].Trim() == "BEGIN")
            {
                idx++;
 
                while (idx < lines.Length)
                {
                    while (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                        idx++;
 
                    if (idx >= lines.Length)
                        break;
 
                    if (lines[idx].Trim() == "END")
                        break;
 
                    if (!TryParseMessageLenient(lines, ref idx, out TskMessage? message))
                        break;
 
                    recovered.Add(message!);
                }
            }
 
            string backupPath = $"{filePath}.broken.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
 
            File.Copy(filePath, backupPath, overwrite: true);
 
            var document = new TskDocument();
            var ticket = new TskTicket();
 
            foreach (var message in recovered)
                ticket.Messages.Add(message);
 
            document.Tickets.Add(ticket);
 
            await Tsk.WriteAsync(filePath, document);
 
            return new TskRepairResult
            {
                FilePath = filePath,
                WasBroken = true,
                MessagesRecovered = recovered.Count,
                BackupPath = backupPath
            };
        }
 
        private static bool TryParseMessageLenient(
            string[] lines,
            ref int idx,
            out TskMessage? message)
        {
            message = null;
            int start = idx;
 
            if (!TryReadField(lines, ref idx, "UserId", out string? userIdLine)) { idx = start; return false; }
            if (!TryReadField(lines, ref idx, "Username", out string? usernameLine)) { idx = start; return false; }
            if (!TryReadField(lines, ref idx, "Content", out string? contentLine)) { idx = start; return false; }
            if (!TryReadField(lines, ref idx, "Timestamp", out string? timestampLine)) { idx = start; return false; }
 
            string userIdValue = userIdLine!["UserId:".Length..];
            string usernameValue = usernameLine!["Username:".Length..];
            string contentValue = contentLine!["Content:".Length..];
            string timestampValue = timestampLine!["Timestamp:".Length..];
 
            if (!ulong.TryParse(userIdValue, NumberStyles.None, CultureInfo.InvariantCulture, out ulong userId))
            {
                idx = start;
                return false;
            }
 
            if (!DateTimeOffset.TryParse(timestampValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset timestamp))
            {
                idx = start;
                return false;
            }
 
            // Skip a trailing blank separator line if one is present.
            if (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                idx++;
 
            message = new TskMessage
            {
                UserId = userId,
                Username = usernameValue,
                Content = contentValue,
                Timestamp = timestamp.ToString("O")
            };
 
            return true;
        }
 
        private static bool TryReadField(
            string[] lines,
            ref int idx,
            string field,
            out string? line)
        {
            line = null;
 
            if (idx >= lines.Length)
                return false;
 
            string current = lines[idx];
 
            if (!current.StartsWith(field + ":", StringComparison.Ordinal))
                return false;
 
            line = current;
            idx++;
 
            return true;
        }
    }
}
