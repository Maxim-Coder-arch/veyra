namespace Backend.Domain.Entities;

public sealed class SearchHistoryEntry
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string Query { get; set; }
    public required string NormalizedQuery { get; set; }
    public DateTime LastUsedAt { get; set; }
}
