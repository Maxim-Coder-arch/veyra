using System.Text.Json.Serialization;

namespace Backend.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<VideoContentType>))]
public enum VideoContentType
{
    Video = 0,
    Short = 1
}
