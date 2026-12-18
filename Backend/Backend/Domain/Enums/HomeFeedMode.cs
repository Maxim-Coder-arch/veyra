using System.Text.Json.Serialization;

namespace Backend.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<HomeFeedMode>))]
public enum HomeFeedMode
{
    Popular,
    Personalized
}
