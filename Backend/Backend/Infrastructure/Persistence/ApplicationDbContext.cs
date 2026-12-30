using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> User { get; set; }
    public DbSet<ExternalLogin> ExternalLogins { get; set; }
    public DbSet<Channel> Channels { get; set; }
    public DbSet<Video> Videos { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<CommentReaction> CommentReactions { get; set; }
    public DbSet<ChannelSubscription> ChannelSubscriptions { get; set; }
    public DbSet<ChannelSubscriptionEvent> ChannelSubscriptionEvents { get; set; }
    public DbSet<VideoReaction> VideoReactions { get; set; }
    public DbSet<VideoView> VideoViews { get; set; }
    public DbSet<VideoVariant> VideoVariants { get; set; }
    public DbSet<VideoUploadSession> VideoUploadSessions { get; set; }
    public DbSet<VideoProcessingJob> VideoProcessingJobs { get; set; }
    public DbSet<VideoPlaybackSession> VideoPlaybackSessions { get; set; }
    public DbSet<SearchHistoryEntry> SearchHistory { get; set; }
    public DbSet<SearchQueryStatistic> SearchQueryStatistics { get; set; }
    public DbSet<FeedSession> FeedSessions { get; set; }
    public DbSet<FeedSessionItem> FeedSessionItems { get; set; }
    public DbSet<FeedImpression> FeedImpressions { get; set; }
    public DbSet<VideoStatsCollection> VideoStatsCollection { get; set; }
    public DbSet<VideoStatsHourly> VideoStatsHourly { get; set; }
    public DbSet<TrendingSnapshot> TrendingSnapshots { get; set; }
    public DbSet<TrendingEntry> TrendingEntries { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<UserAvatar> UserAvatars { get; set; }
    public DbSet<ChannelImage> ChannelImages { get; set; }
    public DbSet<UserPrivacySettings> UserPrivacySettings { get; set; }
    public DbSet<UserNotificationSettings> UserNotificationSettings { get; set; }
    public DbSet<UserNotification> UserNotifications { get; set; }
    public DbSet<UserPreferences> UserPreferences { get; set; }
    public DbSet<EmailChangeRequest> EmailChangeRequests { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasOne(u => u.Channel)
            .WithOne(c => c.User)
            .HasForeignKey<Channel>(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Channel>()
            .HasIndex(c => c.Slug)
            .IsUnique();

        modelBuilder.Entity<ExternalLogin>()
            .HasIndex(e => new { e.Provider, e.ProviderUserId })
            .IsUnique();

        modelBuilder.ApplyConfiguration(new VideoConfiguration());
        modelBuilder.ApplyConfiguration(new CommentConfiguration());
        modelBuilder.ApplyConfiguration(new CommentReactionConfiguration());
        modelBuilder.ApplyConfiguration(new ChannelSubscriptionConfiguration());
        modelBuilder.ApplyConfiguration(new ChannelSubscriptionEventConfiguration());
        modelBuilder.ApplyConfiguration(new VideoReactionConfiguration());
        modelBuilder.ApplyConfiguration(new VideoViewConfiguration());
        modelBuilder.ApplyConfiguration(new VideoVariantConfiguration());
        modelBuilder.ApplyConfiguration(new VideoUploadSessionConfiguration());
        modelBuilder.ApplyConfiguration(new VideoProcessingJobConfiguration());
        modelBuilder.ApplyConfiguration(new VideoPlaybackSessionConfiguration());
        modelBuilder.ApplyConfiguration(new SearchHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new SearchQueryStatisticConfiguration());
        modelBuilder.ApplyConfiguration(new FeedSessionConfiguration());
        modelBuilder.ApplyConfiguration(new FeedSessionItemConfiguration());
        modelBuilder.ApplyConfiguration(new FeedImpressionConfiguration());
        modelBuilder.ApplyConfiguration(new VideoStatsHourlyConfiguration());
        modelBuilder.ApplyConfiguration(new TrendingSnapshotConfiguration());
        modelBuilder.ApplyConfiguration(new TrendingEntryConfiguration());
        modelBuilder.ApplyConfiguration(new VideoStatsCollectionConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new UserAvatarConfiguration());
        modelBuilder.ApplyConfiguration(new ChannelImageConfiguration());
        modelBuilder.ApplyConfiguration(new UserPrivacySettingsConfiguration());
        modelBuilder.ApplyConfiguration(new UserNotificationSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new UserNotificationConfiguration());
        modelBuilder.ApplyConfiguration(new UserPreferencesConfiguration());
        modelBuilder.ApplyConfiguration(new EmailChangeRequestConfiguration());
    }
}
