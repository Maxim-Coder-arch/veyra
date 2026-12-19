namespace Backend.Application.Contracts.Channels
{
    public class ChannelSubscriptionResponse
    {
        public Guid ChannelId { get; set; }
        public bool IsSubscribed { get; set; }
        public int SubscribersCount { get; set; }
    }
}
