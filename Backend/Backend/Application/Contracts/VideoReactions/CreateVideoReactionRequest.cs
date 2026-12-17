using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.VideoReactions;

public class CreateVideoReactionRequest
{
    [Required(ErrorMessage = "Укажите видео")]
    public Guid? VideoId { get; set; }

    [Required(ErrorMessage = "Укажите тип реакции")]
    public bool? IsLike { get; set; }
}
