namespace Backend.Application.Contracts.Users;

public class UpdateProfileRequest
{
    public string? Username { get; set; }

    public string? DisplayName { get; set; }

    public string? Description { get; set; }
}
