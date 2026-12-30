using Backend.Application.Common;

namespace Backend.Application.Search;

public sealed class SearchService(ISearchProvider provider)
{
    public async Task<OperationResult<SearchResponse>> SearchAsync(string? input, string[]? types,
        int limit, CancellationToken cancellationToken)
    {
        if (input?.Length > 160 || limit is < 1 or > 40)
            return OperationResult<SearchResponse>.BadRequest("Запрос до 160 символов, лимит от 1 до 40.");

        var requested = new HashSet<SearchType>();
        foreach (var name in types ?? [])
        {
            if (!Enum.TryParse<SearchType>(name, true, out var type) ||
                !type.ToString().Equals(name, StringComparison.OrdinalIgnoreCase))
                return OperationResult<SearchResponse>.BadRequest("Неизвестный тип результата.");
            requested.Add(type);
        }
        if (requested.Count == 0) requested.UnionWith(Enum.GetValues<SearchType>());

        var query = SearchNormalizer.Normalize(input ?? "");
        if (query is null) return OperationResult<SearchResponse>.Success(new SearchResponse());
        if (query.Terms.Length > 16)
            return OperationResult<SearchResponse>.BadRequest("Используйте до 16 слов.");

        var results = await provider.SearchAsync(query, requested, limit, cancellationToken);
        return OperationResult<SearchResponse>.Success(results);
    }
}
