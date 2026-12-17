namespace Backend.Application.Common;

public class OperationResult
{
    protected OperationResult(OperationStatus status, string? message = null)
    {
        Status = status;
        Message = message;
    }

    public OperationStatus Status { get; }
    public string? Message { get; }
    public bool IsSuccess => Status is OperationStatus.Success or OperationStatus.Created;

    public static OperationResult Success(string? message = null) =>
        new(OperationStatus.Success, message);

    public static OperationResult BadRequest(string message) =>
        new(OperationStatus.BadRequest, message);

    public static OperationResult Unauthorized(string message) =>
        new(OperationStatus.Unauthorized, message);

    public static OperationResult NotFound(string? message = null) =>
        new(OperationStatus.NotFound, message);

    public static OperationResult Conflict(string message) =>
        new(OperationStatus.Conflict, message);

    public static OperationResult ServiceUnavailable(string message) =>
        new(OperationStatus.ServiceUnavailable, message);
}

public class OperationResult<T> : OperationResult
{
    private OperationResult(OperationStatus status, T? data, string? message = null)
        : base(status, message)
    {
        Data = data;
    }

    public T? Data { get; }

    public static OperationResult<T> Success(T data) =>
        new(OperationStatus.Success, data);

    public static OperationResult<T> Created(T data) =>
        new(OperationStatus.Created, data);

    public new static OperationResult<T> BadRequest(string message) =>
        new(OperationStatus.BadRequest, default, message);

    public new static OperationResult<T> Unauthorized(string message) =>
        new(OperationStatus.Unauthorized, default, message);

    public new static OperationResult<T> NotFound(string? message = null) =>
        new(OperationStatus.NotFound, default, message);

    public new static OperationResult<T> Conflict(string message) =>
        new(OperationStatus.Conflict, default, message);

    public new static OperationResult<T> ServiceUnavailable(string message) =>
        new(OperationStatus.ServiceUnavailable, default, message);
}
