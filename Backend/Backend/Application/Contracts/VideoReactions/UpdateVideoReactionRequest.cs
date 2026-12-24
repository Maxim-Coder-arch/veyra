using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.VideoReactions;

public class UpdateVideoReactionRequest
{
    [Required(ErrorMessage = "Укажите тип реакции")]
    public bool? IsLike { get; set; }
}
