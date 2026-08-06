using System.Diagnostics.Tracing;
using System.Globalization;

namespace TskLib
{
    internal static class TskParser
    {
        public static TskDocument Parse(string text)
        {
            var document = new TskDocument();

            var lines = text.Split(
                new[] { "\r\n", "\n", "\r" },
                StringSplitOptions.None
            );

            int idx = 0;

            while (idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
                idx++;

            if (idx >= lines.Length || lines[idx].Trim() != "BEGIN")
                throw new TskParseException(
                    $"Expected BEGIN at line {idx + 1}"
                );

            idx++;

            var ticket = new TskTicket();

            while (true)
            {
                while (idx < lines.Length &&
                    string.IsNullOrWhiteSpace(lines[idx]))
                {
                    idx++;
                }

                if (idx >= lines.Length)
                    throw new TskParseException(
                        "Unexpected end of file. Expected END."
                    );

                if (lines[idx].Trim() == "END")
                {
                    idx++;
                    break;
                }

                var message = ParseMessage(lines, ref idx);

                ticket.Messages.Add(message);
            }

            document.Tickets.Add(ticket);

            return document;
        }
        private static TskMessage ParseMessage(string[] lines, ref int idx)
        {
            string userIdLine = ReadRequired(lines, ref idx, "UserId");
            string usernameLine = ReadRequired(lines, ref idx, "Username");
            string contentLine = ReadRequired(lines, ref idx, "Content");
            string timestampLine = ReadRequired(lines, ref idx, "Timestamp");

            idx++;

            string userIdValue = GetValue(userIdLine, "UserId");

            if(!ulong.TryParse(userIdValue,System.Globalization.NumberStyles.None, CultureInfo.InvariantCulture, out ulong userId))
            {
                throw new TskParseException(
                    $"Invalid UserId: '{userIdValue}'"
                );
            }

            string timestampValue = GetValue(timestampLine, "Timestamp");

            if(!DateTimeOffset.TryParse(timestampValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset timestamp))
            {
                throw new TskParseException(
                    $"Invalid Timestamp: '{timestampValue}'"
                );
            }

            return new TskMessage
            {
                UserId = userId,
                Username = GetValue(usernameLine, "Username"),
                Content = GetValue(contentLine, "Content"),
                Timestamp = timestamp.ToString("O")
            };
        }

        private static string ReadRequired(
            string[] lines,
            ref int idx,
            string field
        )
        {
            while(idx < lines.Length && string.IsNullOrWhiteSpace(lines[idx]))
            {
                idx++;
            }
            if(idx >= lines.Length)
            {
                throw new TskParseException(
                    $"Unexpected EOF. Expected {field}"
                );
            }

            string line = lines[idx++];

            if(!line.StartsWith(field + ":", StringComparison.Ordinal))
            {
                throw new TskParseException(
                    $"Expected {field} at {idx}."
                );
            }

            return line;
        }

        private static string GetValue(string line, string field)
        {
             return line[(field.Length + 1)..];
        }
    }
}
