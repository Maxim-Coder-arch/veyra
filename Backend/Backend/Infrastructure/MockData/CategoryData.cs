using Backend.Domain.Entities;

namespace Backend.Infrastructure.MockData
{
    public class CategoryData
    {
        private static List<Category>? _categories;

        public static List<Category> GetMockCategories(int count = 15)
        {
            if (_categories != null)
            {
                return _categories;
            }

            List<Category> categories = new List<Category>();

            Random random = new Random(42);

            string[] baseTopics =
            {
                "Программирование", "Игры", "Гаджеты", "Наука", "Музыка",
                "Путешествия", "Кулинария", "Спорт", "Кино", "Авто",
                "Дизайн", "Маркетинг", "Психология", "Финансы", "Юмор"
            };

            string[] subTopics =
            {
                "Обзоры", "Туториалы", "Новости", "Стримы", "Подкасты",
                "Аналитика", "Лайфхаки", "Интервью", "Эксперименты", "Топы"
            };

            for (int i = 1; i <= count; i++)
            {
                string baseTopic = baseTopics[random.Next(baseTopics.Length)];

                string subTopic = subTopics[random.Next(subTopics.Length)];

                string? description;

                if (i % 5 == 0)
                {
                    description = null;
                }
                else
                {
                    description = $"Автоматически сгенерированное описание для категории «{baseTopic}: {subTopic}».";
                }

                categories.Add(new Category
                {
                    Id = Guid.NewGuid(),

                    Name = $"{baseTopic}: {subTopic} #{i}",

                    Description = description
                });
            }

            _categories = categories;

            return _categories;
        }
    }
}