namespace Backend.Application.Contracts.Channels;

public sealed class PublicChannelResponse : ChannelResponse
{
    public int SubscribersCount { get; set; }
    public int VideosCount { get; set; }
    public bool IsSubscribedByCurrentUser { get; set; }
}
