using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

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
            }

            var lines = text.Split(
                new[] { "\r\n", "\n", "\r" },
                StringSplitOptions.None
            );

            var recovered = new List<Dictionary<string, object>>();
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

                    if (!TryParseMessageLenient(lines, ref idx, out Dictionary<string, object>? message))
                    {
                        idx++;
                        continue;
                    }

                    recovered.Add(message!);
                }
            }

            string backupPath = $"{filePath}.broken.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
            File.Copy(filePath, backupPath, overwrite: true);

            var document = new TskDocument();

            foreach (var message in recovered)
                document.Messages.Add(message);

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
            out Dictionary<string, object>? message)
        {
            message = null;
            var tempMessage = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            bool readAnyField = false;

            while (idx < lines.Length)
            {
                string line = lines[idx].Trim();

                if (string.IsNullOrWhiteSpace(line))
                {
                    idx++;
                    break;
                }

                if (line == "END")
                {
                    break;
                }

                int separatorIdx = line.IndexOf(':', StringComparison.Ordinal);

                if (separatorIdx == -1)
                {
                    idx++;
                    continue;
                }

                string key = line[..separatorIdx].Trim();
                string val = line[(separatorIdx + 1)..].Trim();

                tempMessage[key] = val;
                readAnyField = true;

                idx++;
            }

            if (readAnyField)
            {
                message = tempMessage;
                return true;
            }

            return false;
        }
    }
}
