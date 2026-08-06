using System.Collections.Concurrent;

namespace TskLib
{
    internal static class TskInsert
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

        private static SemaphoreSlim GetLock(string path)
            => Locks.GetOrAdd(
                Path.GetFullPath(path),
                _ => new SemaphoreSlim(1, 1)
            );

        public static async Task InsertAsync(string filePath, TskMessage message)
        {
            SemaphoreSlim semaphore = GetLock(filePath);

            await semaphore.WaitAsync();

            try
            {
                TskDocument document = await Tsk.ReadAsync(filePath);

                TskTicket ticket;

                if (document.Tickets.Count == 0)
                {
                    ticket = new TskTicket();
                    document.Tickets.Add(ticket);
                }
                else
                {
                    ticket = document.Tickets[0];
                }

                ticket.Messages.Add(message);

                await Tsk.WriteAsync(filePath, document);
            }
            finally
            {
                semaphore.Release();
            }
        }

        public static void Insert(string filePath, TskMessage message)
        {
            Tsk.Read(filePath);
            var lines = File.ReadAllLines(filePath).ToList();

            int endIndex = lines.FindLastIndex(
                line => line.Trim() == "END"
            );

            if (endIndex == -1)
            {
                throw new TskParseException("Expected END.");
            }

            var messageLines = new[]
            {
                $"UserId:{message.UserId}",
                $"Username:{message.Username}",
                $"Content:{message.Content}",
                $"Timestamp:{message.Timestamp}",
                ""
            };

            lines.InsertRange(endIndex, messageLines);

            File.WriteAllLines(filePath, lines);
        }
    }
}