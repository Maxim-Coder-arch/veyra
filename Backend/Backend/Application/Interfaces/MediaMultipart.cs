namespace Backend.Application.Interfaces;

/// <summary>Временная ссылка на загрузку части multipart-объекта и момент её истечения.</summary>
public sealed record MediaUploadPartUrl(Uri Url, DateTimeOffset ExpiresAt);

/// <summary>Часть multipart-загрузки, уже принятая хранилищем.</summary>
public sealed record MediaUploadedPart(int PartNumber, string ETag, long Size);

/// <summary>Результат завершения multipart-загрузки.</summary>
public sealed record MediaCompletedUpload(string? ETag, long Size);

/// <summary>
/// Ошибка хранилища медиафайлов, не зависящая от конкретного провайдера.
/// Позволяет прикладному слою отличать сбои хранилища от ошибок валидации.
/// </summary>
public class MediaStorageException : Exception
{
    public MediaStorageException(string message, bool isUploadNotFound = false, Exception? innerException = null)
        : base(message, innerException)
    {
        IsUploadNotFound = isUploadNotFound;
    }

    /// <summary>Multipart-загрузка с указанным идентификатором отсутствует в хранилище.</summary>
    public bool IsUploadNotFound { get; }
}
