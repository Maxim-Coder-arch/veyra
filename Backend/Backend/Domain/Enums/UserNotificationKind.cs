using System.Text.Json.Serialization;

namespace Backend.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<UserNotificationKind>))]
public enum UserNotificationKind
{
    NewVideo,
    CommentReply,
    Mention,
    NewSubscriber,
    PasswordChanged,
    EmailChanged
}
