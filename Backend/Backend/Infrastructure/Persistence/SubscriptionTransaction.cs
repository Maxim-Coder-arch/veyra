using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Persistence;

internal static class SubscriptionTransaction
{
    internal static async Task<T> RunAsync<T>(
        ApplicationDbContext context,
        Guid subscriberId,
        Func<Task<T>> change,
        CancellationToken cancellationToken)
    {
        if (!context.Database.IsRelational())
        {
            return await change();
        }

        return await context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(token);
                // Account deletion takes the same lock before reading outgoing subscriptions.
                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"""SELECT "Id" FROM "User" WHERE "Id" = {subscriberId} FOR UPDATE""", token);
                var result = await change();
                await transaction.CommitAsync(token);
                return result;
            }
            catch
            {
                context.ChangeTracker.Clear();
                throw;
            }
        }, cancellationToken);
    }
}
