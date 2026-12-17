using Backend.Application.Common;
using Backend.Application.Contracts.Users;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class UserProfileHelper
{
    public const long MaxAvatarSizeBytes = 3 * 1024 * 1024;
    private const int MaxAvatarSourceDimension = 4096;
    private const int MaxAvatarDimension = 1024;
    public const string AvatarRoute = "/api/users/me/avatar";

    private readonly ApplicationDbContext _context;

    public UserProfileHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<UserProfileResponse>> GetMeAsync(Guid userId)
    {
        var user = await _context.User
            .Include(u => u.Avatar)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserProfileResponse>.NotFound();
        }

        return OperationResult<UserProfileResponse>.Success(ToProfileResponse(user));
    }

    public async Task<OperationResult<UserProfileResponse>> UpdateMeAsync(
        Guid userId,
        UpdateProfileRequest request)
    {
        var username = request.Username?.Trim() ?? string.Empty;
        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        if (username.Length < 3 || username.Length > 30)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Имя пользователя должно содержать от 3 до 30 символов");
        }

        if (displayName.Length == 0)
        {
            displayName = username;
        }

        if (displayName.Length > 50)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Отображаемое имя должно содержать не более 50 символов");
        }

        if (description != null && description.Length > 500)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Описание должно содержать не более 500 символов");
        }

        var user = await _context.User
            .Include(u => u.Avatar)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserProfileResponse>.NotFound();
        }

        var normalizedUsername = username.ToLowerInvariant();
        var usernameTaken = await _context.User.AnyAsync(u =>
            u.Id != userId && u.Username.ToLower() == normalizedUsername);

        if (usernameTaken)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Пользователь с таким именем уже существует");
        }

        // Настройки публичного канала (Name, Slug) меняются только через Channel API.
        user.Username = username;
        user.DisplayName = displayName;
        user.Description = description;
        user.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Пользователь с таким именем уже существует");
        }

        return OperationResult<UserProfileResponse>.Success(ToProfileResponse(user));
    }

    public async Task<OperationResult<UserProfileResponse>> UploadAvatarAsync(Guid userId, byte[] content)
    {
        if (content.Length == 0)
        {
            return OperationResult<UserProfileResponse>.BadRequest("Файл не выбран");
        }

        if (content.Length > MaxAvatarSizeBytes)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Размер файла не должен превышать 3 МБ");
        }

        var contentType = ImageProcessingHelper.DetectContentType(content);
        if (contentType == null)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                ImageProcessingHelper.SupportedFormatsMessage);
        }

        // Перекодируем изображение: удаляются метаданные (EXIF, GPS и т.п.) и любая
        // посторонняя нагрузка в файле (полиглоты), а размеры ограничиваются.
        var sanitized = ImageProcessingHelper.Reencode(
            content,
            contentType,
            MaxAvatarSourceDimension,
            MaxAvatarDimension,
            MaxAvatarDimension);
        if (sanitized == null)
        {
            return OperationResult<UserProfileResponse>.BadRequest(
                "Не удалось обработать изображение или его размеры слишком велики");
        }

        content = sanitized;

        var user = await _context.User
            .Include(u => u.Avatar)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserProfileResponse>.NotFound();
        }

        var now = DateTime.UtcNow;

        if (user.Avatar == null)
        {
            var avatar = new UserAvatar
            {
                UserId = userId,
                Content = content,
                ContentType = contentType,
                UpdatedAt = now
            };

            _context.UserAvatars.Add(avatar);
            user.Avatar = avatar;
        }
        else
        {
            user.Avatar.Content = content;
            user.Avatar.ContentType = contentType;
            user.Avatar.UpdatedAt = now;
        }

        user.AvatarUrl = BuildAvatarUrl(user.Avatar);
        user.UpdatedAt = now;

        await _context.SaveChangesAsync();

        return OperationResult<UserProfileResponse>.Success(ToProfileResponse(user));
    }

    public async Task<OperationResult<UserAvatarFile>> GetAvatarAsync(Guid userId)
    {
        var avatar = await _context.UserAvatars
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId);

        if (avatar == null)
        {
            return OperationResult<UserAvatarFile>.NotFound();
        }

        return OperationResult<UserAvatarFile>.Success(new UserAvatarFile
        {
            Content = avatar.Content,
            ContentType = avatar.ContentType
        });
    }

    public async Task<OperationResult<UserProfileResponse>> DeleteAvatarAsync(Guid userId)
    {
        var user = await _context.User
            .Include(u => u.Avatar)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserProfileResponse>.NotFound();
        }

        if (user.Avatar != null)
        {
            _context.UserAvatars.Remove(user.Avatar);
            user.Avatar = null;
        }

        user.AvatarUrl = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return OperationResult<UserProfileResponse>.Success(ToProfileResponse(user));
    }

    public static string? BuildAvatarUrl(UserAvatar? avatar)
    {
        if (avatar == null)
        {
            return null;
        }

        var updatedAt = DateTime.SpecifyKind(avatar.UpdatedAt, DateTimeKind.Utc);
        var version = new DateTimeOffset(updatedAt).ToUnixTimeMilliseconds();

        return $"{AvatarRoute}?v={version}";
    }

    private static UserProfileResponse ToProfileResponse(User user)
    {
        return new UserProfileResponse
        {
            Id = user.Id,
            Username = user.Username,
            DisplayName = user.DisplayName,
            Email = user.Email ?? string.Empty,
            AvatarUrl = BuildAvatarUrl(user.Avatar) ?? user.AvatarUrl,
            Description = user.Description,
            CreatedAt = user.CreatedAt
        };
    }
}
