using Backend.Application.Interfaces;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Backend.Tests;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"veyra-tests-{Guid.NewGuid()}";

    public FakeEmailSender EmailSender { get; } = new();

    public string DatabaseName => _databaseName;

    static AuthApiFactory()
    {
        // Program reads configuration before WebApplicationFactory test overrides are applied,
        // so the required secrets are provided through environment variables.
        Environment.SetEnvironmentVariable("Jwt__Key", "test-only-signing-key-0123456789abcdef0123456789");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "veyra_api");
        Environment.SetEnvironmentVariable("Jwt__Audience", "veyra_clients");
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            "Host=localhost;Database=unused;Username=unused;Password=unused");
        // Фоновый воркер обработки отключён в интеграционных тестах: тесты обработки вызывают сервис напрямую.
        Environment.SetEnvironmentVariable("VideoProcessing__Enabled", "false");
        Environment.SetEnvironmentVariable("VideoStats__Enabled", "false");
        Environment.SetEnvironmentVariable("Trending__Enabled", "false");
        Environment.SetEnvironmentVariable("Notifications__EmailWorkerEnabled", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }
}
