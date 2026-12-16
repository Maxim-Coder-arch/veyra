namespace Backend.Application.Contracts.Channels
{
    public class ChannelResponse
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;

        public string? AvatarUrl { get; set; }
    }
}
