using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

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

            public static async Task InsertAsync(string filePath, Dictionary<string, object> message)
            {
                SemaphoreSlim semaphore = GetLock(filePath);
                await semaphore.WaitAsync();

                try
                {
                    TskDocument document = await Tsk.ReadAsync(filePath);

                    document.Messages.Add(message);

                    await Tsk.WriteAsync(filePath, document);
                }
                finally
                {
                    semaphore.Release();
                }
            }

            public static void Insert(string filePath, Dictionary<string, object> message)
            {
                Tsk.Read(filePath);
                var lines = File.ReadAllLines(filePath).ToList();

                int endIndex = lines.FindLastIndex(line => line.Trim() == "END");
                if (endIndex == -1) throw new TskParseException("Expected END.");

                var messageLines = message
                    .Select(kvp => $"{kvp.Key}:{kvp.Value}")
                    .ToList();

                messageLines.Add("");
                lines.InsertRange(endIndex, messageLines);
                File.WriteAllLines(filePath, lines);
            }
    }
}
