namespace Backend.Application.Contracts.Videos;

public class PlaybackSessionResponse
{
    public Guid SessionId { get; set; }
    public Guid VideoId { get; set; }
    public string MasterPlaylistUrl { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
