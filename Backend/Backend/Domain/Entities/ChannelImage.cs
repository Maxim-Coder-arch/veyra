using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class ChannelImage
{
    public Guid ChannelId { get; set; }
    public ChannelImageKind Kind { get; set; }

    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }

    public Channel Channel { get; set; } = null!;
}
