using Backend.Domain.Entities;

namespace Backend.Infrastructure.MockData
{
    public class VideoReactionData
    {
        private static List<VideoReaction>? _reactions;

        public static List<VideoReaction> GetMockReactions(List<Guid>? userIds = null, List<Guid>? videoIds = null, int count = 300)
        {
            if (_reactions != null)
            {
                return _reactions;
            }

            List<VideoReaction> reactions = new List<VideoReaction>();

            Random random = new Random(42);

            HashSet<(Guid, Guid)> existingPairs = new HashSet<(Guid, Guid)>();


            userIds ??= Enumerable.Range(0, 15).Select(_ => Guid.NewGuid()).ToList();

            videoIds ??= Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToList();

            for (int i = 0; i < count; i++)
            {
                Guid userId = userIds[random.Next(userIds.Count)];

                Guid videoId = videoIds[random.Next(videoIds.Count)];

                if (!existingPairs.Add((userId, videoId)))
                    continue;

                reactions.Add(new VideoReaction
                {
                    Id = Guid.NewGuid(),

                    UserId = userId,

                    VideoId = videoId,

                    IsLike = random.Next(100) < 80,

                    CreatedAt = DateTime.UtcNow.AddDays(-random.Next(0, 30))
                });
            }

            _reactions = reactions;

            return _reactions;
        }
    }
}