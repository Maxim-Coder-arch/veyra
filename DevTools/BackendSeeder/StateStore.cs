using System.Text.Json;

namespace BackendSeeder;

/// <summary>
/// Состояние импорта: маппинг внешних id манифестов на id Backend и отметки об активности.
/// Файл хранится локально (state/ игнорируется Git) и не содержит секретов.
/// </summary>
public sealed class SeederState
{
    public int Version { get; set; } = 1;
    public string? BatchId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Dictionary<string, CreatorState> Creators { get; set; } = new();
    public Dictionary<string, VideoState> Videos { get; set; } = new();
    public Dictionary<string, ActivityState> Activity { get; set; } = new();
}

public sealed class CreatorState
{
    public string Id { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid ChannelId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class VideoState
{
    public string Id { get; set; } = string.Empty;
    public Guid VideoId { get; set; }
    public Guid AuthorUserId { get; set; }
    public Guid? UploadSessionId { get; set; }
    /// <summary>uploaded, processing, ready, published или failed.</summary>
    public string Status { get; set; } = string.Empty;
    public string? Error { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ActivityState
{
    public string VideoId { get; set; } = string.Empty;
    public bool Done { get; set; }
    public int Views { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
    public int Comments { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class StateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _path;

    public StateStore(string path)
    {
        _path = System.IO.Path.GetFullPath(path);
    }

    public string FilePath => _path;

    public SeederState Load()
    {
        if (!File.Exists(_path))
        {
            return new SeederState();
        }

        using var stream = File.OpenRead(_path);
        var state = JsonSerializer.Deserialize<SeederState>(stream, JsonOptions) ?? new SeederState();
        state.Creators ??= new Dictionary<string, CreatorState>();
        state.Videos ??= new Dictionary<string, VideoState>();
        state.Activity ??= new Dictionary<string, ActivityState>();
        return state;
    }

    public void Save(SeederState state)
    {
        state.UpdatedAt = DateTimeOffset.UtcNow;
        var directory = System.IO.Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = _path + ".tmp";
        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(temporary, json);
        File.Move(temporary, _path, overwrite: true);
    }
}
