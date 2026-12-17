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

            List<Channel> channels = new List<Channel>();

            List<User> users = UserData.GetMockUsers(count);

            Random random = new Random(42);

            string[] prefixes = { "Pro", "Tech", "Super", "Daily", "Real", "Top", "Cool", "Mega", "Just", "Next" };

            string[] nouns = { "Code", "Gamer", "Vlog", "Review", "Studio", "TV", "Lab", "Hub", "World", "Space" };

            for (int i = 0; i < users.Count; i++)
            {
                string prefix = prefixes[random.Next(prefixes.Length)];

                string noun = nouns[random.Next(nouns.Length)];

                int number = i + 1;

                string name = $"{prefix} {noun} #{number}";

                string slug = $"{prefix.ToLower()}-{noun.ToLower()}-{number}";

                channels.Add(new Channel
                {
                    Id = Guid.NewGuid(),

                    UserId = users[i].Id,

                    Name = name,

                    Slug = slug,

                    AvatarUrl = number % 5 == 0 ? null : $"https://dicebear.com{slug}"
                });
            }

            _channels = channels;

            return _channels;
        }
    }
}