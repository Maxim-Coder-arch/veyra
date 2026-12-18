using System.Text.Json.Serialization;

namespace Backend.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<VideoVisibility>))]
public enum VideoVisibility
{
    Public = 0,
    Unlisted = 1,
    Private = 2
}
