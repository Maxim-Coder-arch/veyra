namespace Backend.Domain.Entities;

public class Category
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Video> Videos { get; set; } = new List<Video>();
}
