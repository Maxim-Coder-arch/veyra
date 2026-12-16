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

            var users = new List<User>();
            var random = new Random(42);

            string[] firstNames = { "Алексей", "Мария", "Дмитрий", "Анна", "Иван", "Елена", "Максим", "Ольга", "Артем", "София" };
            string[] lastNames = { "Смирнов", "Иванов", "Кузнецов", "Попов", "Соколов", "Лебедев", "Козлов", "Новиков", "Морозов", "Волков" };

            for (int i = 1; i <= count; i++)
            {
                var firstName = firstNames[random.Next(firstNames.Length)];
                var lastName = lastNames[random.Next(lastNames.Length)];
                var username = $"user_{i}_{random.Next(100, 999)}";
                var createdAt = DateTime.UtcNow.AddDays(-random.Next(30, 700));

                users.Add(new User
                {
                    Id = Guid.NewGuid(),
                    Email = $"{username}@example.com",
                    PasswordHash = $"hashed_password_{i}",
                    Username = username,
                    DisplayName = $"{firstName} {lastName}",
                    AvatarUrl = i % 5 == 0
                        ? null
                        : $"https://dicebear.com{username}",
                    Description = i % 3 == 0
                        ? null
                        : $"Привет! Я {firstName}, смотрю и создаю интересный контент.",
                    Role = i == 1 ? UserRole.Admin : UserRole.User,
                    Status = UserStatus.Active,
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
