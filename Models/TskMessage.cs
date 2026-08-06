namespace TskLib
{
    public sealed class TskMessage
    {
        public required ulong UserId { get; init; } = 0;
        public required string Username { get; init; } = string.Empty;
        public required string Timestamp { get; init; } = DateTimeOffset.UtcNow.ToString("O");
        public required string Content { get; init; } = string.Empty;
    }
}
