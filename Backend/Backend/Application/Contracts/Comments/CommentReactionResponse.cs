namespace Backend.Application.Contracts.Comments
{
    public class CommentReactionResponse
    {
        public Guid CommentId { get; set; }

        // true — лайк, false — дизлайк, null — реакции нет.
        public bool? IsLike { get; set; }
        public int LikesCount { get; set; }
        public int DislikesCount { get; set; }
    }
}
