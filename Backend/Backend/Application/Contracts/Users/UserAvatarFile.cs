namespace Backend.Application.Contracts.Users;

public class UserAvatarFile
{
    public byte[] Content { get; set; } = [];

    public string ContentType { get; set; } = string.Empty;
}
