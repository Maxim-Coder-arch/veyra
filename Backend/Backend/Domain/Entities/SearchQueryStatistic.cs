namespace Backend.Domain.Entities;

public sealed class SearchQueryStatistic
{
    public required string QueryKey { get; set; }
    public int Bucket { get; set; }
    public string? PublicQuery { get; set; }
    public long Executions { get; set; }
    public double Score { get; set; }
    public DateTime LastUsedAt { get; set; }
}
