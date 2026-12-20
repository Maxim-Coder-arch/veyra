namespace Backend.Application.Contracts.Library;

/// <summary>Страница раздела «Ваша библиотека» с cursor-пагинацией.</summary>
public class LibraryPageResponse<T>
{
    public List<T> Items { get; set; } = new();
    public string? NextCursor { get; set; }
    public bool HasMore { get; set; }
}
