using Backend.Domain.Entities;

namespace Backend.Infrastructure.MockData
{
    public class ChannelData
    {
        private static List<Channel>? _channels;

        public static List<Channel> GetMockChannels(int count = 15)
        {
            if (_channels != null)
            {
                return _channels;
            }

            var channels = new List<Channel>();
            var users = UserData.GetMockUsers(count);
            var random = new Random(42);

            string[] prefixes = { "Pro", "Tech", "Super", "Daily", "Real", "Top", "Cool", "Mega", "Just", "Next" };
            string[] nouns = { "Code", "Gamer", "Vlog", "Review", "Studio", "TV", "Lab", "Hub", "World", "Space" };

            for (int i = 0; i < users.Count; i++)
            {
                var prefix = prefixes[random.Next(prefixes.Length)];
                var noun = nouns[random.Next(nouns.Length)];
                var number = i + 1;

                var name = $"{prefix} {noun} #{number}";
                var slug = $"{prefix.ToLower()}-{noun.ToLower()}-{number}";

                channels.Add(new Channel
                {
                    Id = Guid.NewGuid(),
                    UserId = users[i].Id,
                    Name = name,
                    Slug = slug,
                    AvatarUrl = number % 5 == 0
                        ? null
                        : $"https://dicebear.com{slug}"
                });
            }

            _channels = channels;
            return _channels;
        }
    }
}