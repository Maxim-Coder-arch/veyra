using Backend.Application;
using Backend.Infrastructure;
using System.Threading.RateLimiting;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Слишком много запросов. Повторите попытку позже." },
            cancellationToken);
    };

    // Лимиты считаются отдельно для каждого IP-адреса клиента.
    static string GetClientKey(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    static RateLimitPartition<string> FixedWindowByIp(
        HttpContext httpContext,
        string policyName,
        int permitLimit,
        TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"{policyName}:{GetClientKey(httpContext)}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0,
                AutoReplenishment = true
            });

    options.AddPolicy(RateLimitPolicies.Login, httpContext =>
        FixedWindowByIp(httpContext, RateLimitPolicies.Login, 5, TimeSpan.FromMinutes(1)));

    options.AddPolicy(RateLimitPolicies.Register, httpContext =>
        FixedWindowByIp(httpContext, RateLimitPolicies.Register, 5, TimeSpan.FromMinutes(10)));

    options.AddPolicy(RateLimitPolicies.TokenRefresh, httpContext =>
        FixedWindowByIp(httpContext, RateLimitPolicies.TokenRefresh, 30, TimeSpan.FromMinutes(1)));
});

var app = builder.Build();

// Production schemas are managed separately, never as a side effect of a deploy.
if (app.Environment.IsDevelopment() && app.Configuration.GetValue("Database:ApplyMigrations", true))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Liveness only. No database or object storage traffic on platform probes.
app.MapGet("/api/health/live", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();

public partial class Program;
