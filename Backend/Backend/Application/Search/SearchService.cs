using Backend.Application.Common;

namespace Backend.Application.Search;

public sealed class SearchService(ISearchProvider provider, SearchActivity activity, SearchContinuations continuations)
{
    public async Task<OperationResult<SearchResponse>> SearchAsync(string? input, string[]? types,
        int limit, CancellationToken cancellationToken, Guid? userId = null,
        SearchOptions? options = null, string? cursor = null)
    {
        if (input?.Length > 160 || input?.Contains((char)0) == true || limit is < 1 or > 40)
            return OperationResult<SearchResponse>.BadRequest("Запрос до 160 символов, лимит от 1 до 40.");

        options ??= new SearchOptions();
        if (!options.IsValid)
            return OperationResult<SearchResponse>.BadRequest("Некорректные параметры поиска.");

        var requested = new HashSet<SearchType>();
        foreach (var name in types ?? [])
        {
            if (!Enum.TryParse<SearchType>(name, true, out var type) || !Enum.IsDefined(type) ||
                !type.ToString().Equals(name, StringComparison.OrdinalIgnoreCase))
                return OperationResult<SearchResponse>.BadRequest("Неизвестный тип результата.");
            requested.Add(type);
        }
        if (requested.Count == 0) requested.UnionWith(Enum.GetValues<SearchType>());

        var identity = new SearchIdentity(userId, input ?? "", string.Join(",", requested.Order()), options, limit);
        var previous = cursor == null ? null : continuations.Read(cursor, identity);
        if (cursor != null && previous == null)
            return OperationResult<SearchResponse>.BadRequest("Курсор поиска неверен или устарел.");

        var query = SearchNormalizer.Normalize(input ?? "");
        if (query is null) return OperationResult<SearchResponse>.Success(new SearchResponse());
        if (query.Terms.Length > 16)
            return OperationResult<SearchResponse>.BadRequest("Используйте до 16 слов.");

        query = query with { Options = options, Continuation = previous, AsOf = previous?.AsOf ?? query.AsOf };
        var results = await provider.SearchAsync(query, requested, limit, cancellationToken);
        if (previous == null)
            await activity.RecordAsync(userId, input!, query, results, cancellationToken);

        if (results.Videos.HasMore || results.Shorts.HasMore || results.Channels.HasMore || results.Categories.HasMore)
            results = results with { NextCursor = continuations.Save(identity, query, results) };
        return OperationResult<SearchResponse>.Success(results);
    }
}
