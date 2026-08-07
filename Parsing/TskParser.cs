using System;
using System.Collections.Generic;
using System.Text;

namespace TskLib
{
    internal static class TskParser
    {
        private static readonly HashSet<string> ReservedKeys =
            new(StringComparer.Ordinal)
            {
                "UserId",
                "Username",
                "Content",
                "Timestamp",
                "MessageId",
                "ChannelId",
                "IsBot"
            };

        public static TskDocument Parse(string text)
        {
            var document = new TskDocument();

            var lines = text.Split(
                new[] { "\r\n", "\n", "\r" },
                StringSplitOptions.None
            );

            int idx = 0;

            while (idx < lines.Length &&
                   string.IsNullOrWhiteSpace(lines[idx]))
                idx++;

            if (idx >= lines.Length ||
                lines[idx].Trim() != "BEGIN")
            {
                throw new TskParseException(
                    $"Expected BEGIN at line {idx + 1}"
                );
            }

            idx++;

            while (true)
            {
                while (idx < lines.Length &&
                       string.IsNullOrWhiteSpace(lines[idx]))
                    idx++;

                if (idx >= lines.Length)
                    throw new TskParseException(
                        "Unexpected end of file. Expected END."
                    );

                if (lines[idx].Trim() == "END")
                    break;

                document.Messages.Add(
                    ParseMessage(lines, ref idx)
                );
            }

            return document;
        }

        private static Dictionary<string, object> ParseMessage(
            string[] lines,
            ref int idx)
        {
            var message = new Dictionary<string, object>(
                StringComparer.OrdinalIgnoreCase
            );

            while (idx < lines.Length)
            {
                string raw = lines[idx];

                if (string.IsNullOrWhiteSpace(raw))
                {
                    idx++;
                    break;
                }

                int separator = raw.IndexOf(':');

                if (separator == -1)
                    throw new TskParseException(
                        $"Malformed line {idx + 1}"
                    );

                string key = raw[..separator].Trim();
                string value = raw[(separator + 1)..];

                if (!ReservedKeys.Contains(key))
                {
                    throw new TskParseException(
                        $"Unknown field '{key}' at line {idx + 1}"
                    );
                }

                if (message.ContainsKey(key))
                {
                    throw new TskParseException(
                        $"Duplicate field '{key}' at line {idx + 1}"
                    );
                }

                if (value.Trim() == "\"\"\"")
                {
                    idx++;

                    var builder = new StringBuilder();

                    while (idx < lines.Length)
                    {
                        if (lines[idx].Trim() == "\"\"\"")
                            break;

                        builder.Append(lines[idx]);

                        if (idx + 1 < lines.Length &&
                            lines[idx + 1].Trim() != "\"\"\"")
                        {
                            builder.Append('\n');
                        }

                        idx++;
                    }

                    if (idx >= lines.Length)
                    {
                        throw new TskParseException(
                            $"Unclosed multiline string for '{key}'"
                        );
                    }

                    message[key] = TskEscape.UnescapeString(
                        builder.ToString()
                    );

                    idx++;
                }
                else
                {
                    message[key] = value.Trim();
                    idx++;
                }

                foreach (string required in ReservedKeys)
                {
                    if (!message.ContainsKey(required))
                    {
                        throw new TskParseException(
                            $"Missing required field '{required}'"
                        );
                    }
                }
            }

            return message;
        }
    }
}
