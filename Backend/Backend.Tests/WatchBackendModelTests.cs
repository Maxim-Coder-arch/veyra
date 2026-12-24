using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class WatchBackendModelTests
{
    [Fact]
    public async Task CommentModel_HasUnlimitedDepth_SoftDeleteAndRestrictSelfReference()
    {
        await using var factory = new AuthApiFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.Null(typeof(Comment).GetProperty("MaxDepth"));
        Assert.NotNull(typeof(Comment).GetProperty("IsDeleted"));
        Assert.NotNull(typeof(Comment).GetProperty("Reactions"));

        var commentType = db.Model.FindEntityType(typeof(Comment));
        Assert.NotNull(commentType);
        Assert.NotNull(commentType!.FindProperty("IsDeleted"));

        // Глубина хранится как обычный столбец без клиентского ограничения MaxDepth.
        var depthProperty = commentType.FindProperty("Depth");
        Assert.NotNull(depthProperty);
        Assert.Equal(0, depthProperty!.GetDefaultValue());

        var parentForeignKey = commentType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType == commentType &&
                          fk.Properties.Any(p => p.Name == nameof(Comment.ParentCommentId)));
        Assert.Equal(DeleteBehavior.Restrict, parentForeignKey.DeleteBehavior);

        Assert.Contains(commentType.GetIndexes(),
            index => index.Properties.Select(p => p.Name).SequenceEqual(new[] { "VideoId", "ParentCommentId", "CreatedAt", "Id" }));
    }

    [Fact]
    public async Task CommentReactionAndChannelSubscription_HaveUniqueIndexesAndCascades()
    {
        await using var factory = new AuthApiFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var reactionType = db.Model.FindEntityType(typeof(CommentReaction));
        Assert.NotNull(reactionType);
        Assert.Contains(reactionType!.GetIndexes(),
            index => index.IsUnique &&
                     index.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CommentReaction.UserId), nameof(CommentReaction.CommentId) }));
        Assert.All(reactionType.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior));

        var subscriptionType = db.Model.FindEntityType(typeof(ChannelSubscription));
        Assert.NotNull(subscriptionType);
        Assert.Contains(subscriptionType!.GetIndexes(),
            index => index.IsUnique &&
                     index.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(ChannelSubscription.UserId), nameof(ChannelSubscription.ChannelId) }));
        Assert.All(subscriptionType.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior));
    }
}
