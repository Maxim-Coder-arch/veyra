using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.MockData
{
    public class UserData
    {
        private static List<User>? _users;

        public static List<User> GetMockUsers(int count = 15)
        {
            if (_users != null)
            {
                return _users;
            }

            List<User> users = new List<User>();

            Random random = new Random(42);

            string[] firstNames = { "Алексей", "Мария", "Дмитрий", "Анна", "Иван", "Елена", "Максим", "Ольга", "Артем", "София" };

            string[] lastNames = { "Смирнов", "Иванов", "Кузнецов", "Попов", "Соколов", "Лебедев", "Козлов", "Новиков", "Морозов", "Волков" };

            for (int i = 1; i <= count; i++)
            {
                string firstName = firstNames[random.Next(firstNames.Length)];

                string lastName = lastNames[random.Next(lastNames.Length)];

                string username = $"user_{i}_{random.Next(100, 999)}";

                DateTime createdAt = DateTime.UtcNow.AddDays(-random.Next(30, 700));

                string? avatarUrl;
                if (i % 5 == 0)
                {
                    avatarUrl = null;
                }
                else
                {
                    avatarUrl = $"https://dicebear.com{username}";
                }

                string? description;
                if (i % 3 == 0)
                {
                    description = null;
                }
                else
                {
                    description = $"Привет! Я {firstName}, смотрю и создаю интересный контент.";
                }

                users.Add(new User
                {
                    Id = Guid.NewGuid(),

                    Email = $"{username}@example.com",

                    PasswordHash = $"hashed_password_{i}",

                    Username = username,

                    DisplayName = $"{firstName} {lastName}",

                    AvatarUrl = avatarUrl,

                    Description = description,

                    CreatedAt = createdAt,

                    UpdatedAt = createdAt.AddDays(random.Next(1, 20)),

                    LastLoginAt = DateTime.UtcNow.AddHours(-random.Next(1, 72))
                });
            }

            _users = users;

            return _users;
        }
    }
}