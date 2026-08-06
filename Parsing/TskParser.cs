using System;
using System.Collections.Generic;
using System.Text;

namespace TskLib
{
    internal static class TskParser
    {
        public static TskDocument Parse(string text)
        {
            var document = new TskDocument();
            var lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            int idx = 0;

            while (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                idx++;

            if (idx >= lines.Length || lines[idx].Trim() != "BEGIN")
                throw new TskParseException($"Expected BEGIN at line {idx + 1}");

            idx++;

            while (true)
            {
                while (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                {
                    idx++;
                }

                if (idx >= lines.Length)
                    throw new TskParseException("Unexpected end of file. Expected END.");

                string currentLineClean = lines[idx].Trim();

                if (currentLineClean == "END")
                {
                    idx++;
                    break;
                }

                var message = ParseMessageDynamic(lines, ref idx);
                document.Messages.Add(message);
            }

            return document;
        }

        private static Dictionary<string, object> ParseMessageDynamic(string[] lines, ref int idx)
        {
            var messageData = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            while (idx < lines.Length)
            {
                string rawLine = lines[idx];
                string lineTrimmed = rawLine.Trim();

                if (lineTrimmed == "END")
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(lineTrimmed))
                {
                    if (idx + 1 < lines.Length)
                    {
                        string nextLine = lines[idx + 1].Trim();
                        int nextColon = nextLine.IndexOf(':', StringComparison.Ordinal);
                        if (nextColon != -1)
                        {
                            string nextKey = nextLine[..nextColon].Trim();
                            if (nextKey == "UserId" || nextKey == "Username" ||
                                nextKey == "Content" || nextKey == "Timestamp" ||
                                nextKey == "MessageId" || nextKey == "END")
                            {
                                idx++;
                                break;
                            }
                        }
                    }
                    else
                    {
                        idx++;
                        break;
                    }
                }

                int separatorIdx = rawLine.IndexOf(':', StringComparison.Ordinal);
                bool isStructuralKey = false;
                string key = "";
                string val = "";

                if (separatorIdx != -1)
                {
                    key = rawLine[..separatorIdx].Trim();
                    val = rawLine[(separatorIdx + 1)..].Trim();

                    if (key == "UserId" || key == "Username" ||
                        key == "Timestamp" || key == "MessageId")
                    {
                        isStructuralKey = true;
                    }
                }

                if (isStructuralKey)
                {
                    messageData[key] = val;
                    idx++;
                }
                else if (separatorIdx != -1 && rawLine[..separatorIdx].Trim() == "Content")
                {
                    var contentBuilder = new StringBuilder();
                    contentBuilder.Append(rawLine[(separatorIdx + 1)..].Trim());
                    idx++;

                    while (idx < lines.Length)
                    {
                        string nextRaw = lines[idx];
                        string nextTrim = nextRaw.Trim();

                        if (nextTrim == "END") break;

                        int nextColonIdx = nextRaw.IndexOf(':', StringComparison.Ordinal);
                        if (nextColonIdx != -1)
                        {
                            string nextKey = nextRaw[..nextColonIdx].Trim();
                            if (nextKey == "UserId" || nextKey == "Username" ||
                                nextKey == "Timestamp" || nextKey == "MessageId")
                            {
                                break;
                            }
                        }

                        if (string.IsNullOrWhiteSpace(nextTrim) && idx + 1 < lines.Length)
                        {
                            string doubleNext = lines[idx + 1].Trim();
                            int doubleColon = doubleNext.IndexOf(':', StringComparison.Ordinal);
                            if (doubleColon != -1)
                            {
                                string dk = doubleNext[..doubleColon].Trim();
                                if (dk == "UserId" || dk == "Username" || dk == "Timestamp" || dk == "MessageId" || dk == "END")
                                {
                                    break;
                                }
                            }
                        }

                        contentBuilder.AppendLine();
                        contentBuilder.Append(nextRaw);
                        idx++;
                    }

                    messageData["Content"] = contentBuilder.ToString();
                }
                else
                {
                    if (messageData.TryGetValue("Content", out var existingContent))
                    {
                        messageData["Content"] = existingContent.ToString() + Environment.NewLine + rawLine;
                    }
                    else
                    {
                        messageData["Content"] = rawLine;
                    }
                    idx++;
                }
            }

            return messageData;
        }
    }
}
