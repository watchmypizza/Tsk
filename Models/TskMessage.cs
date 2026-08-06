namespace TskLib
{
    public sealed class TskMessage
    {
        public required ulong UserId { get; init; }
        public required string Username { get; init; }
        public required string Timestamp { get; init; }
        public required string Content { get; init; }
    }
}
