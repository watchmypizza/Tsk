using System.Text.Json;

namespace TskLib
{
    internal static class TskConverter
    {
        public static void Convert(string filePath, string outputFolder) {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"JSON file not found.", filePath);
            }

            Directory.CreateDirectory(outputFolder);

            string json = File.ReadAllText(filePath);

            using JsonDocument document = JsonDocument.Parse(json);
            var transcripts = document.RootElement.GetProperty("transcripts");

            foreach(var ticket in transcripts.EnumerateObject()) {
                string ticketName = ticket.Name;
                string outputPath = Path.Combine(outputFolder, $"{ticketName}.tsk");

                var lines = new List<string> { "BEGIN", "" };

                foreach (var user in ticket.Value.EnumerateObject())
                {
                    string userId = user.Name;

                    foreach (var message in user.Value
                        .GetProperty("messages")
                        .EnumerateArray())
                    {
                        string username = message.GetProperty("username").GetString() ?? "";
                        string content = message.GetProperty("content").GetString() ?? "";
                        string timestamp = message.GetProperty("timestamp").GetString() ?? "";

                        if (user.Name == "System")
                        {
                            userId = "1";
                            username = "System";
                        }

                        lines.Add($"UserId:{userId}");
                        lines.Add($"Username:{username}");
                        lines.Add($"Content:{content}");
                        lines.Add($"Timestamp:{timestamp}");
                        lines.Add("");
                    }
                }

                lines.Add("END");

                File.WriteAllLines(outputPath, lines);
            }
        }
    }
}
