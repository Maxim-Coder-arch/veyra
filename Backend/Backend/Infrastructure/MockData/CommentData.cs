using Backend.Domain.Entities;

namespace Backend.Infrastructure.MockData
{
    public class CommentData
    {
        private static List<Comment>? _comments;

        public static List<Comment> GetMockComments(List<Guid>? authorIds = null, List<Guid>? videoIds = null, int count = 250)
        {
            if (_comments != null)
            {
                return _comments;
            }

            List<Comment> comments = new List<Comment>();

            Random random = new Random(42);

            authorIds ??= Enumerable.Range(0, 15).Select(_ => Guid.NewGuid()).ToList();

            videoIds ??= Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToList();

            string[] sampleTexts =
            {
                "Отличное видео! Все понятно объяснил, спасибо за контент.",
                "А на какой минуте начинается разбор самой главной темы?",
                "Жду продолжение этой рубрики!",
                "Очень полезный материал, забрал в закладки.",
                "Звук немного тихий, но подача супер!",
                "Подписался, буду следить за новыми выпусками.",
                "Не совсем согласен с автором, но за старания лайк.",
                "Лучшее объяснение из всех, что я видел на эту тему."
            };

            for (int i = 1; i <= count; i++)
            {
                DateTime createdAt = DateTime.UtcNow.AddDays(-random.Next(0, 30)).AddMinutes(-random.Next(0, 1440));

                DateTime? updatedAt;

                if (i % 8 == 0)
                {
                    updatedAt = createdAt.AddMinutes(random.Next(5, 120));
                }
                else
                {
                    updatedAt = null;
                }

                comments.Add(new Comment
                {
                    Id = Guid.NewGuid(),

                    AuthorId = authorIds[random.Next(authorIds.Count)],

                    VideoId = videoIds[random.Next(videoIds.Count)],

                    Text = sampleTexts[random.Next(sampleTexts.Length)],

                    CreatedAt = createdAt,

                    UpdatedAt = updatedAt
                });
            }

            _comments = comments;

            return _comments;
        }
    }
}