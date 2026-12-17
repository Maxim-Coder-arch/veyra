namespace Backend.Domain.Enums;

public enum VideoUploadStatus
{
    Initiated = 0,
    Uploading = 1,
    Completing = 2,
    Completed = 3,
    Cancelled = 4,
    Expired = 5,
    Failed = 6
}
