using Backend.Domain.Entities;

namespace Backend.Infrastructure.MockData
{
    public class VideoData
    {
        private static List<Video>? _videos;

        public static List<Video> GetMockVideos()
        {
            if (_videos != null)
            {
                return _videos;
            }

            List<Video> videos = new List<Video>();

            Random random = new Random(42);

            List<Guid> authorIds = Enumerable.Range(0, 15).Select(_ => Guid.NewGuid()).ToList();

            List<Guid> categoryIds = Enumerable.Range(0, 8).Select(_ => Guid.NewGuid()).ToList();

            string[] topics =
            {
                "C# и .NET", "Игровой стрим", "Обзор гаджетов", "Кулинария",
                "Путешествия", "Спорт и фитнес", "Научпоп", "Музыкальный клип"
            };

            for (int i = 1; i <= 100; i++)
            {
                string topic = topics[random.Next(topics.Length)];

                string? thumbnailUrl;
                if (i % 10 == 0)
                {
                    thumbnailUrl = null;
                }
                else
                {
                    thumbnailUrl = $"https://picsum.photos{i}/640/360";
                }

                videos.Add(new Video
                {
                    Id = Guid.NewGuid(),

                    Title = $"{topic}: Выпуск #{i}",

                    Description = $"Подробное описание для видеоролика #{i} на тему «{topic}». Здесь много полезной информации.",

                    VideoUrl = $"https://example.com{i}.mp4",

                    ThumbnaiUrl = thumbnailUrl,

                    AuthorId = authorIds[random.Next(authorIds.Count)],

                    CategoryId = categoryIds[random.Next(categoryIds.Count)],

                    ViewsCount = random.NextInt64(0, 1_500_000),

                    CreatedAt = DateTime.UtcNow.AddDays(-random.Next(0, 365)).AddMinutes(-random.Next(0, 1440))
                });
            }

            _videos = videos;

            return _videos;
        }
    }
}