using Backend.Application.Common;

namespace Backend.Application.Search;

public sealed record SearchSuggestion(string Query, string Source, Guid? HistoryId = null);

public sealed class SearchSuggestions(
    ISearchHistoryStore history, ISearchStatistics statistics, ILogger<SearchSuggestions> logger)
{
    internal const int Limit = 10;

    public async Task<OperationResult<IReadOnlyList<SearchSuggestion>>> GetAsync(
        Guid? userId, string? input, CancellationToken token)
    {
        if (input?.Length > 160 || input?.Contains((char)0) == true)
            return OperationResult<IReadOnlyList<SearchSuggestion>>.BadRequest("Некорректный запрос.");

        var results = new List<SearchSuggestion>();
        var prefix = SearchNormalizer.Normalize(input ?? "");
        if (prefix is null || prefix.Text.Length < 2)
            return OperationResult<IReadOnlyList<SearchSuggestion>>.Success(results);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            if (userId.HasValue)
            {
                foreach (var item in await history.ReadAsync(userId.Value, token))
                {
                    var text = SearchNormalizer.Normalize(item.Query)?.Text;
                    if (text != null && text.StartsWith(prefix.Text, StringComparison.Ordinal) && seen.Add(text))
                        results.Add(new SearchSuggestion(item.Query, "history", item.Id));
                }
            }

            if (results.Count < Limit)
            {
                foreach (var text in await statistics.PopularAsync(prefix.Text, Limit, token))
                {
                    if (seen.Add(text)) results.Add(new SearchSuggestion(text, "popular"));
                    if (results.Count == Limit) break;
                }
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Search suggestions unavailable ({ErrorType})", ex.GetType().Name);
            if (results.Count == 0)
                return OperationResult<IReadOnlyList<SearchSuggestion>>.ServiceUnavailable("Подсказки временно недоступны.");
        }
        return OperationResult<IReadOnlyList<SearchSuggestion>>.Success(results);
    }
}
