using System.Text.RegularExpressions;

namespace Backend.Application.Search;

public interface ISearchStatistics
{
    Task IncrementAsync(string normalized, bool isPublic, CancellationToken token);
    Task<IReadOnlyList<string>> PopularAsync(string prefix, int limit, CancellationToken token);
}

public sealed class SearchActivity(
    ISearchHistoryStore history, ISearchStatistics statistics, ILogger<SearchActivity> logger)
{
    public async Task RecordAsync(Guid? userId, string original, SearchQuery query,
        SearchResponse results, CancellationToken token)
    {
        if (userId.HasValue)
        {
            await TryRecordAsync("history", () => history.SaveAsync(userId.Value, original, query.Text, token), token);
        }

        await TryRecordAsync("statistics", () => statistics.IncrementAsync(
            query.Text, IsPublicPhrase(query.Text, results), token), token);
    }

    // Only whole words already present in public catalog labels may be suggested to others.
    internal static bool IsPublicPhrase(string text, SearchResponse results)
    {
        if (text.Length is < 2 or > 80 || !Regex.IsMatch(text, @"^[\p{L}\p{N} #+.\-]+$") ||
            Regex.IsMatch(text, @"\d{5}|(?:\d[ .\-]*){7}")) return false;

        var labels = results.Videos.Items.Select(v => v.Title)
            .Concat(results.Shorts.Items.Select(v => v.Title))
            .Concat(results.Channels.Items.Select(c => c.Name))
            .Concat(results.Categories.Items.Select(c => c.Name));

        return labels.Any(label => SearchNormalizer.Normalize(label) is { } normalized &&
            (" " + normalized.Text + " ").Contains(" " + text + " ", StringComparison.Ordinal));
    }

    private async Task TryRecordAsync(string operation, Func<Task> save, CancellationToken token)
    {
        try
        {
            await save();
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Search {Operation} write failed ({ErrorType})", operation, ex.GetType().Name);
        }
    }
}
