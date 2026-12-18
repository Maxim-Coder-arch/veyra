namespace Backend.Application.Common;

public sealed class VideoProcessingException : Exception
{
    public VideoProcessingException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
