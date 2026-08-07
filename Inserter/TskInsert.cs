using System.Collections.Concurrent;
using System.IO;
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

        public static async Task InsertAsync(
            string filePath,
            Dictionary<string, object> message)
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

        public static void Insert(
            string filePath,
            Dictionary<string, object> message)
        {
            TskDocument document = Tsk.Read(filePath);

            document.Messages.Add(message);

            Tsk.Write(filePath, document);
        }
    }
}
