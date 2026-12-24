using System.Text.Json.Serialization;

namespace Backend.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<VideoStatus>))]
public enum VideoStatus
{
    Ready = 0,
    Uploading = 1,
    Processing = 2,
    Failed = 3
}
