using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Backend.Application.Contracts.Auth;
using Backend.Application.Contracts.Channels;
using Backend.Application.Contracts.Comments;
using Backend.Application.Contracts.Users;
using Backend.Application.Contracts.VideoReactions;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BackendSeeder;

public sealed class SeedRunner
{
    private const string DefaultUserAgent = "BackendSeeder/1.0 (Veyra dev data)";
    private const string DefaultIpAddress = "127.0.0.1";

    private static readonly string[] CommentTemplates =
    {
        "Отличное видео, спасибо!",
        "Очень красивые кадры.",
        "Спасибо за материал, было интересно.",
        "Хорошая работа, хочется ещё.",
        "Посмотрел с удовольствием.",
        "Полезное видео, подписался на канал.",
        "Качественная съёмка и приятный монтаж.",
        "Класс, продолжай в том же духе!"
    };

    private static readonly string[] ShortCommentTemplates =
    {
        "Классный короткий ролик!",
        "Затягивает с первых секунд.",
        "Хочу ещё такие Shorts.",
        "Отличная вертикальная съёмка.",
        "Мгновенно поднял настроение!"
    };

    private static readonly string[] ReplyTemplates =
    {
        "Спасибо за отзыв!",
        "Рад, что понравилось.",
        "Спасибо, старался!"
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly SeederOptions _options;
    private readonly StateStore _stateStore;
    private readonly IPartUploader _uploader;

    public SeedRunner(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        SeederOptions options,
        StateStore stateStore,
        IPartUploader uploader)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _options = options;
        _stateStore = stateStore;
        _uploader = uploader;
    }

    private string ConnectionString =>
        _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Не настроена строка подключения DefaultConnection");

    public async Task<int> ValidateAsync(CancellationToken cancellationToken)
    {
        var (manifests, result) = await LoadManifestsAsync(cancellationToken);
        if (manifests == null)
        {
            PrintValidation(result);
            return 2;
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var categoryNames = await db.Categories.AsNoTracking().Select(c => c.Name).ToListAsync(cancellationToken);
        var categories = new HashSet<string>(categoryNames, StringComparer.Ordinal);
        ManifestValidator.ValidateCategoriesAgainstDatabase(manifests, categories, result);

        var target = EnvironmentGuard.Describe(ConnectionString);
        var users = await db.User.CountAsync(cancellationToken);
        var channels = await db.Channels.CountAsync(cancellationToken);
        var videos = await db.Videos.CountAsync(cancellationToken);

        PrintValidation(result);
        Console.WriteLine($"Манифест: batchId={manifests.Batch.BatchId}, авторов={manifests.Creators.Creators.Count}, " +
                          $"видео={manifests.Videos.Videos.Count} ({manifests.Batch.Counts.RegularVideos} обычных, " +
                          $"{manifests.Batch.Counts.Shorts} Shorts), объём={FormatBytes(manifests.Batch.TotalSizeBytes)}");
        Console.WriteLine($"БД: {target.Describe()} ({(target.IsLocal ? "локальная" : "удалённая")}); " +
                          $"сейчас пользователей={users}, каналов={channels}, видео={videos}, категорий={categoryNames.Count}");
        Console.WriteLine(result.IsValid ? "Проверка пройдена." : "Проверка не пройдена.");
        return result.IsValid ? 0 : 1;
    }

    public async Task<int> ImportAsync(CancellationToken cancellationToken)
    {
        var target = EnvironmentGuard.EnsureWriteAllowed(ConnectionString, _options.AllowRemoteWrite);
        Console.WriteLine($"Импорт в БД: {target.Describe()} ({(target.IsLocal ? "локальная" : "удалённая, подтверждена --allow-remote-write")})");

        var (manifests, validation) = await LoadManifestsAsync(cancellationToken);
        if (manifests == null || !validation.IsValid)
        {
            PrintValidation(validation);
            return 1;
        }

        Dictionary<string, Guid> categoryIds;
        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var categories = await db.Categories.AsNoTracking().ToListAsync(cancellationToken);
            var names = new HashSet<string>(categories.Select(c => c.Name), StringComparer.Ordinal);
            ManifestValidator.ValidateCategoriesAgainstDatabase(manifests, names, validation);
            if (!validation.IsValid)
            {
                PrintValidation(validation);
                return 1;
            }

            categoryIds = categories.ToDictionary(c => c.Name, c => c.Id, StringComparer.Ordinal);
        }

        var state = _stateStore.Load();
        state.BatchId = manifests.Batch.BatchId;

        await ImportCreatorsAsync(manifests, state, cancellationToken);
        if (_options.OnlyCreators)
        {
            _stateStore.Save(state);
            Console.WriteLine("Импорт ограничен авторами (--only-creators).");
            return 0;
        }

        await ImportVideosAsync(manifests, state, categoryIds, cancellationToken);
        if (_options.WaitSeconds > 0)
        {
            await WaitForReadyAsync(state, cancellationToken);
        }
        else
        {
            await RefreshStatusesAsync(state, cancellationToken);
        }

        await PublishReadyAsync(manifests, state, categoryIds, cancellationToken);
        _stateStore.Save(state);
        PrintImportSummary(state);
        return 0;
    }

    public async Task<int> ActivityAsync(CancellationToken cancellationToken)
    {
        EnvironmentGuard.EnsureWriteAllowed(ConnectionString, _options.AllowRemoteWrite);
        var (manifests, validation) = await LoadManifestsAsync(cancellationToken);
        if (manifests == null || !validation.IsValid)
        {
            PrintValidation(validation);
            return 1;
        }

        var state = _stateStore.Load();
        await RefreshStatusesAsync(state, cancellationToken);

        var creators = state.Creators.Values
            .Where(c => c.UserId != Guid.Empty)
            .OrderBy(c => c.Id, StringComparer.Ordinal)
            .ToList();
        if (creators.Count < 2)
        {
            Console.WriteLine("Недостаточно импортированных авторов для создания активности. Сначала выполните import.");
            return 1;
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var playbackHelper = scope.ServiceProvider.GetRequiredService<VideoPlaybackHelper>();
        var reactionHelper = scope.ServiceProvider.GetRequiredService<VideoReactionHelper>();
        var commentHelper = scope.ServiceProvider.GetRequiredService<CommentHelper>();

        var created = 0;
        foreach (var video in manifests.Videos.Videos)
        {
            if (!state.Videos.TryGetValue(video.Id, out var videoState) || videoState.VideoId == Guid.Empty)
            {
                continue;
            }

            if (state.Activity.TryGetValue(video.Id, out var existing) && existing.Done)
            {
                continue;
            }

            var entity = await db.Videos.FirstOrDefaultAsync(v => v.Id == videoState.VideoId, cancellationToken);
            if (entity == null)
            {
                continue;
            }

            if (entity.Status != VideoStatus.Ready)
            {
                Console.WriteLine($"  - {video.Id}: пропуск активности, статус {entity.Status}");
                continue;
            }

            var viewers = creators.Where(c => c.UserId != entity.AuthorId).Select(c => c.UserId).ToList();
            if (viewers.Count == 0)
            {
                continue;
            }

            var activity = await CreateActivityAsync(
                db, playbackHelper, reactionHelper, commentHelper, entity, video, viewers, cancellationToken);
            state.Activity[video.Id] = activity;
            _stateStore.Save(state);
            created++;
            Console.WriteLine(
                $"  + {video.Id}: просмотры={activity.Views}, лайки={activity.Likes}, дизлайки={activity.Dislikes}, комментарии={activity.Comments}");
        }

        Console.WriteLine($"Активность создана для {created} видео.");
        return 0;
    }

    public async Task<int> ReportAsync(CancellationToken cancellationToken)
    {
        var target = EnvironmentGuard.Describe(ConnectionString);
        var state = _stateStore.Load();
        await RefreshStatusesAsync(state, cancellationToken);

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var creatorIds = state.Creators.Values.Select(c => c.UserId).Where(id => id != Guid.Empty).ToList();
        var videoIds = state.Videos.Values.Select(v => v.VideoId).Where(id => id != Guid.Empty).ToList();

        var usersInDb = await db.User.CountAsync(u => creatorIds.Contains(u.Id), cancellationToken);
        var channelsInDb = await db.Channels.CountAsync(c => creatorIds.Contains(c.UserId), cancellationToken);
        var videos = await db.Videos.AsNoTracking()
            .Where(v => videoIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Status, v.Visibility, v.ContentType, v.ViewsCount, v.DurationSeconds })
            .ToListAsync(cancellationToken);
        var views = await db.VideoViews.CountAsync(v => videoIds.Contains(v.VideoId), cancellationToken);
        var qualifiedViews = await db.VideoViews.CountAsync(v => videoIds.Contains(v.VideoId) && v.IsQualified, cancellationToken);
        var reactions = await db.VideoReactions.AsNoTracking()
            .Where(r => videoIds.Contains(r.VideoId))
            .Select(r => r.IsLike)
            .ToListAsync(cancellationToken);
        var comments = await db.Comments.CountAsync(c => videoIds.Contains(c.VideoId), cancellationToken);

        var report = new
        {
            batchId = state.BatchId ?? "unknown",
            generatedAt = DateTimeOffset.UtcNow,
            database = target.Describe(),
            creators = new
            {
                inState = state.Creators.Count,
                usersInDatabase = usersInDb,
                channelsInDatabase = channelsInDb
            },
            videos = new
            {
                inState = state.Videos.Count,
                inDatabase = videos.Count,
                ready = videos.Count(v => v.Status == VideoStatus.Ready),
                published = videos.Count(v => v.Visibility == VideoVisibility.Public),
                processing = videos.Count(v => v.Status == VideoStatus.Processing),
                failed = videos.Count(v => v.Status == VideoStatus.Failed),
                regular = videos.Count(v => v.ContentType == VideoContentType.Video),
                shorts = videos.Count(v => v.ContentType == VideoContentType.Short),
                totalViewsCounter = videos.Sum(v => v.ViewsCount),
                totalDurationSeconds = videos.Sum(v => v.DurationSeconds ?? 0)
            },
            activity = new
            {
                views,
                qualifiedViews,
                likes = reactions.Count(isLike => isLike),
                dislikes = reactions.Count(isLike => !isLike),
                comments
            }
        };

        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        var reportPath = string.IsNullOrWhiteSpace(_options.ReportPath) ? _stateStore.FilePath + ".report.json" : _options.ReportPath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath))!);
        await File.WriteAllTextAsync(reportPath, json + Environment.NewLine, cancellationToken);

        Console.WriteLine(json);
        Console.WriteLine($"Отчёт сохранён: {reportPath}");
        return 0;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var validateCode = await ValidateAsync(cancellationToken);
        if (validateCode != 0)
        {
            return validateCode;
        }

        var importCode = await ImportAsync(cancellationToken);
        if (importCode != 0)
        {
            return importCode;
        }

        if (!_options.NoActivity)
        {
            await ActivityAsync(cancellationToken);
        }

        return await ReportAsync(cancellationToken);
    }

    private async Task<(LoadedManifests? Manifests, ValidationResult Result)> LoadManifestsAsync(CancellationToken cancellationToken)
    {
        var (manifests, result) = await ManifestValidator.LoadAsync(_options.MediaSeederRoot, cancellationToken);
        if (manifests == null)
        {
            return (null, result);
        }

        if (!string.IsNullOrWhiteSpace(_options.BatchId) &&
            !string.Equals(manifests.Batch.BatchId, _options.BatchId, StringComparison.Ordinal))
        {
            result.AddError($"batchId манифеста '{manifests.Batch.BatchId}' не совпадает с ожидаемым '{_options.BatchId}'");
        }

        return (manifests, result);
    }

    private static void PrintValidation(ValidationResult result)
    {
        foreach (var error in result.Errors)
        {
            Console.WriteLine($"  ERROR: {error}");
        }

        foreach (var warning in result.Warnings)
        {
            Console.WriteLine($"  WARN:  {warning}");
        }
    }

    private async Task ImportCreatorsAsync(LoadedManifests manifests, SeederState state, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var authHelper = scope.ServiceProvider.GetRequiredService<AuthHelper>();
        var profileHelper = scope.ServiceProvider.GetRequiredService<UserProfileHelper>();
        var channelHelper = scope.ServiceProvider.GetRequiredService<ChannelHelper>();

        foreach (var creator in manifests.Creators.Creators)
        {
            var existingUser = await FindUserAsync(db, creator, cancellationToken);

            if (existingUser == null && state.Creators.TryGetValue(creator.Id, out var known) && known.UserId != Guid.Empty)
            {
                existingUser = await db.User.FirstOrDefaultAsync(u => u.Id == known.UserId, cancellationToken);
            }

            Guid userId;
            Guid channelId;
            string status;

            if (existingUser != null)
            {
                userId = existingUser.Id;
                channelId = await db.Channels
                    .Where(c => c.UserId == userId)
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                status = "existing";
            }
            else
            {
                var register = await authHelper.RegisterAsync(new RegisterRequest
                {
                    Email = creator.Email,
                    UserName = creator.Username,
                    DisplayName = creator.DisplayName,
                    Password = GeneratePassword()
                });

                if (!register.IsSuccess || register.Data == null)
                {
                    Console.WriteLine($"  ! {creator.Id}: не удалось создать пользователя: {register.Message}");
                    continue;
                }

                userId = register.Data.Response.User.Id;
                channelId = await db.Channels
                    .Where(c => c.UserId == userId)
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                status = "created";
            }

            var profile = await profileHelper.UpdateMeAsync(userId, new UpdateProfileRequest
            {
                Username = creator.Username,
                DisplayName = creator.DisplayName,
                Description = creator.Description
            });
            if (!profile.IsSuccess)
            {
                Console.WriteLine($"  ! {creator.Id}: профиль не обновлён: {profile.Message}");
            }

            var channel = await channelHelper.UpdateMeAsync(userId, new UpdateChannelRequest
            {
                Name = creator.DisplayName,
                Slug = creator.Slug,
                Description = creator.Description
            });
            if (!channel.IsSuccess)
            {
                Console.WriteLine($"  ! {creator.Id}: канал не обновлён: {channel.Message}");
            }

            state.Creators[creator.Id] = new CreatorState
            {
                Id = creator.Id,
                UserId = userId,
                ChannelId = channelId,
                Username = creator.Username,
                Status = status,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _stateStore.Save(state);
            Console.WriteLine($"  + {creator.Id}: {status} user={userId} username={creator.Username}");
        }
    }

    private static Task<User?> FindUserAsync(ApplicationDbContext db, CreatorEntry creator, CancellationToken cancellationToken)
    {
        var email = creator.Email.ToLowerInvariant();
        var username = creator.Username.ToLowerInvariant();
        return db.User
            .Include(u => u.Channel)
            .FirstOrDefaultAsync(
                u => (u.Email != null && u.Email.ToLower() == email) ||
                     u.Username.ToLower() == username,
                cancellationToken);
    }

    private async Task ImportVideosAsync(
        LoadedManifests manifests,
        SeederState state,
        Dictionary<string, Guid> categoryIds,
        CancellationToken cancellationToken)
    {
        var selected = manifests.Videos.Videos
            .Where(video => !state.Videos.TryGetValue(video.Id, out var existing) ||
                            existing.Status is not ("ready" or "published" or "processing" or "uploaded" or "failed"))
            .ToList();
        if (_options.Limit > 0)
        {
            selected = selected.Take(_options.Limit).ToList();
        }

        if (selected.Count == 0)
        {
            Console.WriteLine("Новых видео для загрузки нет.");
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var uploadHelper = scope.ServiceProvider.GetRequiredService<VideoUploadHelper>();

        foreach (var video in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!state.Creators.TryGetValue(video.AuthorId, out var author) || author.UserId == Guid.Empty)
            {
                Console.WriteLine($"  ! {video.Id}: автор {video.AuthorId} не импортирован");
                continue;
            }

            if (!categoryIds.TryGetValue(video.Category, out var categoryId))
            {
                Console.WriteLine($"  ! {video.Id}: категория '{video.Category}' не найдена в БД");
                continue;
            }

            var fullPath = Path.GetFullPath(Path.Combine(_options.MediaSeederRoot, video.File.Replace('\\', '/')));
            if (!File.Exists(fullPath))
            {
                Console.WriteLine($"  ! {video.Id}: файл не найден: {video.File}");
                continue;
            }

            var actualSize = new FileInfo(fullPath).Length;
            if (actualSize != video.FileSizeBytes)
            {
                Console.WriteLine($"  ! {video.Id}: размер файла {actualSize} не совпадает с манифестом {video.FileSizeBytes}");
                continue;
            }

            // Если видео уже есть в БД — не создаём дубль.
            if (state.Videos.TryGetValue(video.Id, out var knownState) && knownState.VideoId != Guid.Empty)
            {
                var knownEntity = await db.Videos.AsNoTracking()
                    .FirstOrDefaultAsync(v => v.Id == knownState.VideoId, cancellationToken);
                if (knownEntity != null)
                {
                    knownState.Status = MapStatus(knownEntity.Status);
                    if (knownEntity.Status == VideoStatus.Failed)
                    {
                        Console.WriteLine($"  - {video.Id}: видео уже в БД в статусе Failed ({knownState.Error ?? "без причины"})");
                        _stateStore.Save(state);
                        continue;
                    }

                    Console.WriteLine($"  = {video.Id}: уже в БД, статус {knownEntity.Status}");
                    _stateStore.Save(state);
                    continue;
                }
            }

            // Защита от дублей при потерянном state: ищем видео этого автора с тем же названием,
            // типом контента и размером файла.
            var expectedContentType = video.ContentType == "Short" ? VideoContentType.Short : VideoContentType.Video;
            var existingByFields = await db.Videos.AsNoTracking().FirstOrDefaultAsync(
                v => v.AuthorId == author.UserId &&
                     v.Title == video.Title &&
                     v.ContentType == expectedContentType &&
                     v.FileSizeBytes == video.FileSizeBytes,
                cancellationToken);
            if (existingByFields != null)
            {
                state.Videos[video.Id] = new VideoState
                {
                    Id = video.Id,
                    VideoId = existingByFields.Id,
                    AuthorUserId = author.UserId,
                    Status = MapStatus(existingByFields.Status),
                    Error = existingByFields.Status == VideoStatus.Failed ? "видео уже существует в БД в статусе Failed" : null,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _stateStore.Save(state);
                Console.WriteLine($"  = {video.Id}: найдено существующее видео {existingByFields.Id} в БД, статус {existingByFields.Status}");
                continue;
            }

            var videoState = new VideoState
            {
                Id = video.Id,
                AuthorUserId = author.UserId,
                Status = "uploading",
                UpdatedAt = DateTimeOffset.UtcNow
            };
            state.Videos[video.Id] = videoState;

            try
            {
                // Продолжаем незавершённую сессию загрузки, если она ещё активна.
                VideoUploadSessionResponse? session = null;
                if (state.Videos[video.Id].UploadSessionId is { } sessionId && sessionId != Guid.Empty)
                {
                    var sessionState = await uploadHelper.GetStateAsync(sessionId, author.UserId, cancellationToken);
                    if (sessionState.IsSuccess && sessionState.Data != null &&
                        sessionState.Data.Status is "Initiated" or "Uploading" &&
                        sessionState.Data.ExpiresAt > DateTime.UtcNow)
                    {
                        session = sessionState.Data;
                        Console.WriteLine($"  ~ {video.Id}: продолжаем сессию {session.Id}");
                    }
                }

                if (session == null)
                {
                    var created = await uploadHelper.CreateAsync(new CreateVideoUploadRequest
                    {
                        Title = video.Title,
                        Visibility = VideoVisibility.Private,
                        CategoryId = categoryId,
                        FileName = Path.GetFileName(video.File),
                        ContentType = video.ContentType,
                        MimeType = ResolveMimeType(video.Metadata.Format),
                        FileSize = video.FileSizeBytes
                    }, author.UserId, cancellationToken);

                    if (!created.IsSuccess || created.Data == null)
                    {
                        throw new InvalidOperationException($"CreateAsync: {created.Message}");
                    }

                    session = created.Data;
                    videoState.VideoId = session.VideoId;
                    videoState.UploadSessionId = session.Id;
                    videoState.UpdatedAt = DateTimeOffset.UtcNow;
                    _stateStore.Save(state);
                }

                videoState.VideoId = session.VideoId;
                videoState.UploadSessionId = session.Id;

                await UploadPartsAsync(uploadHelper, video, fullPath, author.UserId, session, cancellationToken);

                var completed = await uploadHelper.CompleteAsync(session.Id, author.UserId, cancellationToken);
                if (!completed.IsSuccess)
                {
                    throw new InvalidOperationException($"CompleteAsync: {completed.Message}");
                }

                videoState.Status = "uploaded";
                videoState.Error = null;
                videoState.UpdatedAt = DateTimeOffset.UtcNow;
                _stateStore.Save(state);
                Console.WriteLine($"  + {video.Id}: загружено ({video.ContentType}, {FormatBytes(video.FileSizeBytes)}, частей={session.TotalParts})");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                videoState.Status = "failed";
                videoState.Error = ex.Message;
                videoState.UpdatedAt = DateTimeOffset.UtcNow;
                _stateStore.Save(state);
                Console.WriteLine($"  ! {video.Id}: ошибка загрузки: {ex.Message}");

                if (videoState.UploadSessionId is { } failedSession && failedSession != Guid.Empty)
                {
                    try
                    {
                        await uploadHelper.CancelAsync(failedSession, author.UserId, cancellationToken);
                    }
                    catch
                    {
                        // Отмена — best effort, исходная ошибка уже зафиксирована.
                    }
                }
            }
        }
    }

    private async Task UploadPartsAsync(
        VideoUploadHelper uploadHelper,
        VideoEntry video,
        string fullPath,
        Guid userId,
        VideoUploadSessionResponse session,
        CancellationToken cancellationToken)
    {
        var totalParts = session.TotalParts;
        var urls = await uploadHelper.RequestPartUrlsAsync(
            session.Id,
            userId,
            new RequestVideoUploadPartUrlsRequest
            {
                PartNumbers = Enumerable.Range(1, totalParts).ToList()
            },
            cancellationToken);

        if (!urls.IsSuccess || urls.Data == null)
        {
            throw new InvalidOperationException($"RequestPartUrlsAsync: {urls.Message}");
        }

        var urlByPart = urls.Data.ToDictionary(item => item.PartNumber, item => item.Url);
        var buffer = new byte[VideoUploadHelper.PartSizeBytes];

        await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        for (var partNumber = 1; partNumber <= totalParts; partNumber++)
        {
            if (!urlByPart.TryGetValue(partNumber, out var url))
            {
                throw new InvalidOperationException($"Нет ссылки для части {partNumber}");
            }

            var offset = (long)(partNumber - 1) * VideoUploadHelper.PartSizeBytes;
            var remaining = video.FileSizeBytes - offset;
            var count = (int)Math.Min(VideoUploadHelper.PartSizeBytes, remaining);
            if (count <= 0)
            {
                throw new InvalidOperationException($"Некорректный размер части {partNumber}");
            }

            stream.Seek(offset, SeekOrigin.Begin);
            await ReadExactlyAsync(stream, buffer, count, cancellationToken);
            await _uploader.UploadPartAsync(new Uri(url), buffer, count, cancellationToken);
        }
    }

    private static async Task ReadExactlyAsync(Stream stream, byte[] buffer, int count, CancellationToken cancellationToken)
    {
        var read = 0;
        while (read < count)
        {
            var chunk = await stream.ReadAsync(buffer.AsMemory(read, count - read), cancellationToken);
            if (chunk == 0)
            {
                throw new EndOfStreamException($"Файл короче ожидаемого (прочитано {read} из {count} байт части)");
            }

            read += chunk;
        }
    }

    private async Task RefreshStatusesAsync(SeederState state, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var ids = state.Videos.Values
            .Where(v => v.VideoId != Guid.Empty)
            .Select(v => v.VideoId)
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var statuses = await db.Videos.AsNoTracking()
            .Where(v => ids.Contains(v.Id))
            .Select(v => new { v.Id, v.Status })
            .ToListAsync(cancellationToken);
        var byId = statuses.ToDictionary(item => item.Id, item => item.Status);

        foreach (var video in state.Videos.Values)
        {
            if (video.VideoId != Guid.Empty && byId.TryGetValue(video.VideoId, out var status))
            {
                video.Status = MapStatus(status);
                video.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }
    }

    private async Task WaitForReadyAsync(SeederState state, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(_options.WaitSeconds);
        while (true)
        {
            await RefreshStatusesAsync(state, cancellationToken);
            var pending = state.Videos.Values
                .Where(v => v.Status is "uploaded" or "processing" or "uploading")
                .ToList();
            var ready = state.Videos.Values.Count(v => v.Status == "ready");
            var failed = state.Videos.Values.Count(v => v.Status == "failed");
            Console.WriteLine($"  ожидание обработки: готово={ready}, в обработке/загрузке={pending.Count}, ошибок={failed}");

            if (pending.Count == 0 || DateTime.UtcNow >= deadline)
            {
                break;
            }

            if (_options.ProcessLocal)
            {
                await ProcessPendingJobsAsync(cancellationToken);
                await RefreshStatusesAsync(state, cancellationToken);
                pending = state.Videos.Values.Where(v => v.Status is "uploaded" or "processing").ToList();
                if (pending.Count == 0)
                {
                    break;
                }
            }

            var delay = TimeSpan.FromSeconds(_options.PollSeconds);
            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            await Task.Delay(remaining < delay ? remaining : delay, cancellationToken);
        }

        _stateStore.Save(state);
    }

    private async Task ProcessPendingJobsAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var scope = _scopeFactory.CreateScope();
            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            var job = await helper.ClaimNextAsync(cancellationToken);
            if (job == null)
            {
                return;
            }

            Console.WriteLine($"  ~ локальная обработка задания {job.Id} (видео {job.VideoId})");
            await helper.ProcessJobAsync(job, cancellationToken);
        }
    }

    private async Task PublishReadyAsync(
        LoadedManifests manifests,
        SeederState state,
        Dictionary<string, Guid> categoryIds,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var videoHelper = scope.ServiceProvider.GetRequiredService<VideoHelper>();

        foreach (var video in manifests.Videos.Videos)
        {
            if (!state.Videos.TryGetValue(video.Id, out var videoState) || videoState.Status != "ready")
            {
                continue;
            }

            if (!categoryIds.TryGetValue(video.Category, out var categoryId))
            {
                continue;
            }

            var entity = await db.Videos.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == videoState.VideoId, cancellationToken);
            if (entity == null || entity.Status != VideoStatus.Ready)
            {
                continue;
            }

            if (entity.Visibility == VideoVisibility.Public)
            {
                videoState.Status = "published";
                continue;
            }

            var result = await videoHelper.UpdateMyAsync(
                videoState.AuthorUserId,
                videoState.VideoId,
                new UpdateVideoRequest
                {
                    Title = video.Title,
                    Description = video.Description,
                    CategoryId = categoryId,
                    Visibility = VideoVisibility.Public
                },
                cancellationToken);

            if (result.IsSuccess)
            {
                videoState.Status = "published";
                videoState.Error = null;
                videoState.UpdatedAt = DateTimeOffset.UtcNow;
                Console.WriteLine($"  + {video.Id}: опубликовано");
            }
            else
            {
                videoState.Error = $"публикация: {result.Message}";
                Console.WriteLine($"  ! {video.Id}: не опубликовано: {result.Message}");
            }

            _stateStore.Save(state);
        }
    }

    private async Task<ActivityState> CreateActivityAsync(
        ApplicationDbContext db,
        VideoPlaybackHelper playbackHelper,
        VideoReactionHelper reactionHelper,
        CommentHelper commentHelper,
        Video videoEntity,
        VideoEntry video,
        List<Guid> viewers,
        CancellationToken cancellationToken)
    {
        var seed = StableHash(video.Id);
        var isShort = videoEntity.ContentType == VideoContentType.Short;
        var duration = Math.Max(1, videoEntity.DurationSeconds ?? (int)Math.Round(video.Metadata.DurationSeconds));

        var viewCount = _options.Views ?? (isShort ? 8 + seed % 10 : 4 + seed % 8);
        var likeCount = _options.Likes ?? (1 + (seed / 7) % 5);
        var dislikeCount = (seed / 11) % 2;
        var commentCount = _options.Comments ?? (1 + (seed / 13) % 2);

        var activity = new ActivityState { VideoId = video.Id, UpdatedAt = DateTimeOffset.UtcNow };
        var now = DateTime.UtcNow;

        // Просмотры: playback-сессия создаётся существующим helper'ом, а квалифицированный просмотр
        // фиксируется напрямую — RecordProgressAsync ограничен реальным временем и не подходит для сидирования.
        for (var index = 0; index < viewCount; index++)
        {
            var viewer = viewers[(seed + index) % viewers.Count];
            var alreadyViewed = await db.VideoViews.AsNoTracking()
                .AnyAsync(v => v.VideoId == videoEntity.Id && v.UserId == viewer, cancellationToken);
            if (alreadyViewed)
            {
                continue;
            }

            var source = (VideoViewSource)(1 + (seed + index) % 5);
            var session = await playbackHelper.CreateSessionAsync(videoEntity.Id, viewer, source, cancellationToken);
            if (!session.IsSuccess || session.Data == null)
            {
                Console.WriteLine($"    ~ {video.Id}: не удалось создать playback-сессию: {session.Message}");
                continue;
            }

            db.VideoViews.Add(new VideoView
            {
                Id = Guid.NewGuid(),
                VideoId = videoEntity.Id,
                UserId = viewer,
                SessionId = session.Data.SessionId,
                ViewedAt = now,
                LastProgressAt = now,
                QualifiedAt = now,
                WatchedSeconds = duration,
                ToleranceUsedSeconds = 0,
                IsCompleted = true,
                IsQualified = true,
                Source = source,
                IpAddress = DefaultIpAddress,
                UserAgent = DefaultUserAgent
            });
            videoEntity.ViewsCount += 1;
            await db.SaveChangesAsync(cancellationToken);
            activity.Views += 1;
        }

        // Реакции — через существующий VideoReactionHelper (уникальность UserId+VideoId).
        var reactionViewers = viewers.OrderBy(id => id).ToList();
        for (var index = 0; index < likeCount + dislikeCount; index++)
        {
            var viewer = reactionViewers[(seed + index) % reactionViewers.Count];
            var isLike = index < likeCount;
            var existing = await db.VideoReactions.AsNoTracking()
                .AnyAsync(r => r.VideoId == videoEntity.Id && r.UserId == viewer, cancellationToken);
            if (existing)
            {
                continue;
            }

            var reaction = await reactionHelper.CreateAsync(
                new CreateVideoReactionRequest { VideoId = videoEntity.Id, IsLike = isLike },
                viewer,
                cancellationToken);
            if (!reaction.IsSuccess)
            {
                Console.WriteLine($"    ~ {video.Id}: реакция не создана: {reaction.Message}");
                continue;
            }

            if (isLike)
            {
                activity.Likes += 1;
            }
            else
            {
                activity.Dislikes += 1;
            }
        }

        // Комментарии — через существующий CommentHelper.
        var templates = isShort ? ShortCommentTemplates : CommentTemplates;
        Guid? firstCommentId = null;
        Guid firstCommentAuthor = Guid.Empty;
        for (var index = 0; index < commentCount; index++)
        {
            var viewer = viewers[(seed / 3 + index) % viewers.Count];
            var text = templates[(seed + index) % templates.Length];
            var comment = await commentHelper.CreateAsync(
                new CreateCommentRequest { VideoId = videoEntity.Id, Text = text },
                viewer);
            if (!comment.IsSuccess || comment.Data == null)
            {
                Console.WriteLine($"    ~ {video.Id}: комментарий не создан: {comment.Message}");
                continue;
            }

            activity.Comments += 1;
            if (firstCommentId == null)
            {
                firstCommentId = comment.Data.Id;
                firstCommentAuthor = viewer;
            }
        }

        if (firstCommentId is { } parentId && commentCount > 1)
        {
            var replyAuthor = viewers.FirstOrDefault(id => id != firstCommentAuthor);
            if (replyAuthor != Guid.Empty)
            {
                var reply = await commentHelper.CreateAsync(
                    new CreateCommentRequest
                    {
                        VideoId = videoEntity.Id,
                        Text = ReplyTemplates[seed % ReplyTemplates.Length],
                        ParentCommentId = parentId
                    },
                    replyAuthor);
                if (reply.IsSuccess)
                {
                    activity.Comments += 1;
                }
            }
        }

        activity.Done = true;
        activity.UpdatedAt = DateTimeOffset.UtcNow;
        return activity;
    }

    private void PrintImportSummary(SeederState state)
    {
        var total = state.Videos.Count;
        var uploaded = state.Videos.Values.Count(v => v.Status is "uploaded" or "processing" or "ready" or "published");
        var ready = state.Videos.Values.Count(v => v.Status is "ready" or "published");
        var published = state.Videos.Values.Count(v => v.Status == "published");
        var failed = state.Videos.Values.Count(v => v.Status == "failed");
        Console.WriteLine(
            $"Итог импорта: авторов={state.Creators.Count}, видео={total}, загружено={uploaded}, готово={ready}, " +
            $"опубликовано={published}, ошибок={failed}");
        foreach (var failedVideo in state.Videos.Values.Where(v => v.Status == "failed"))
        {
            Console.WriteLine($"  ! {failedVideo.Id}: {failedVideo.Error}");
        }
    }

    private static string MapStatus(VideoStatus status) => status switch
    {
        VideoStatus.Ready => "ready",
        VideoStatus.Processing => "processing",
        VideoStatus.Uploading => "uploaded",
        VideoStatus.Failed => "failed",
        _ => "unknown"
    };

    private static string ResolveMimeType(string format) => format switch
    {
        "webm" => "video/webm",
        "mp4" => "video/mp4",
        "mov" => "video/quicktime",
        "mkv" => "video/x-matroska",
        _ => "video/webm"
    };

    private static string GeneratePassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        var bytes = RandomNumberGenerator.GetBytes(24);
        var builder = new StringBuilder(24);
        foreach (var value in bytes)
        {
            builder.Append(alphabet[value % alphabet.Length]);
        }

        // Гарантируем наличие букв и цифр по требованиям PasswordPolicy.
        builder[0] = 'A';
        builder[1] = '7';
        return builder.ToString();
    }

    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 2166136261u;
            foreach (var ch in value)
            {
                hash ^= ch;
                hash *= 16777619u;
            }

            return (int)(hash & 0x7FFFFFFF);
        }
    }

    private static string FormatBytes(long bytes) =>
        $"{bytes} B ({bytes / (1024.0 * 1024.0 * 1024.0):F2} GiB)";
}
