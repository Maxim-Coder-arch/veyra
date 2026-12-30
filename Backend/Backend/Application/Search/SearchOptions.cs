namespace Backend.Application.Search;

public enum SearchScope { All, Titles }
public enum SearchPeriod { All, Hour, Day, Week, Month, Year }
public enum SearchDuration { All, Short, Medium, Long }
public enum SearchSort { Relevance, Date, Views, Popularity }

public sealed record SearchOptions
{
    public SearchScope Scope { get; init; }
    public SearchPeriod Period { get; init; }
    public SearchDuration Duration { get; init; }
    public SearchSort Sort { get; init; }
    public int? Cycles { get; init; }

    internal bool IsValid => Enum.IsDefined(Scope) && Enum.IsDefined(Period) &&
        Enum.IsDefined(Duration) && Enum.IsDefined(Sort) && Cycles is null or >= 1 and <= 5;

    internal int Size(SearchType type, int limit) => Cycles is int cycles
        ? cycles * (type switch { SearchType.Video => 3, SearchType.Short => 7, SearchType.Category => 2, _ => 1 })
        : limit;

    internal DateTime? Since(DateTime at) => Period switch
    {
        SearchPeriod.Hour => at.AddHours(-1),
        SearchPeriod.Day => at.AddDays(-1),
        SearchPeriod.Week => at.AddDays(-7),
        SearchPeriod.Month => at.AddDays(-30),
        SearchPeriod.Year => at.AddDays(-365),
        _ => null
    };
}
