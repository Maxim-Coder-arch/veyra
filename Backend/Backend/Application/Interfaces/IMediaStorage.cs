namespace Backend.Application.Interfaces;

/// <summary>
/// Хранилище медиафайлов. Ключ — относительный путь объекта внутри хранилища,
/// например "videos/{videoId}/original.mp4".
/// </summary>
public interface IMediaStorage
{
    /// <summary>Загружает содержимое потока по ключу, заменяя существующий объект.</summary>
    Task SaveAsync(string key, Stream content, string? contentType = null, CancellationToken cancellationToken = default);

    /// <summary>Открывает объект на чтение. Возвращает null, если объекта нет.</summary>
    Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Проверяет наличие объекта по ключу.</summary>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Удаляет объект. Операция идемпотентна: отсутствие объекта не является ошибкой.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает временный подписанный URL для чтения объекта.
    /// Возвращает null, если выбранное хранилище не поддерживает временные ссылки.
    /// </summary>
    Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default);
}

/// <summary>Открытый объект хранилища. Поток освобождается вместе с объектом.</summary>
public sealed class MediaFile : IAsyncDisposable
{
    public MediaFile(Stream content, string? contentType, long? length)
    {
        Content = content;
        ContentType = contentType;
        Length = length;
    }

    public Stream Content { get; }
    public string? ContentType { get; }
    public long? Length { get; }

    public ValueTask DisposeAsync() => Content.DisposeAsync();
}

/// <summary>Временная ссылка на чтение объекта и момент её истечения.</summary>
public sealed record MediaReadUrl(Uri Url, DateTimeOffset ExpiresAt);
