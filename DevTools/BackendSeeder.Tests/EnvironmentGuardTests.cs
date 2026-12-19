using BackendSeeder;
using Xunit;

namespace BackendSeeder.Tests;

public class EnvironmentGuardTests
{
    [Fact]
    public void Localhost_is_detected_as_local()
    {
        var target = EnvironmentGuard.Describe("Host=localhost;Port=5432;Database=veyra_dev;Username=postgres;Password=x");

        Assert.True(target.IsLocal);
        Assert.Equal("veyra_dev", target.Database);
    }

    [Fact]
    public void Remote_host_is_not_local()
    {
        var target = EnvironmentGuard.Describe("Host=db.example.com;Port=5432;Database=veyra;Username=user;Password=x");

        Assert.False(target.IsLocal);
        Assert.Equal("db.example.com", target.Host);
    }

    [Fact]
    public void Remote_write_without_confirmation_is_blocked()
    {
        var connectionString = "Host=db.example.com;Database=veyra;Username=user;Password=x";

        var error = Assert.Throws<ProductionGuardException>(
            () => EnvironmentGuard.EnsureWriteAllowed(connectionString, allowRemoteWrite: false));
        Assert.Contains("db.example.com", error.Message);
        Assert.DoesNotContain("Password=x", error.Message);
    }

    [Fact]
    public void Remote_write_with_confirmation_is_allowed()
    {
        var connectionString = "Host=db.example.com;Database=veyra;Username=user;Password=x";

        var target = EnvironmentGuard.EnsureWriteAllowed(connectionString, allowRemoteWrite: true);

        Assert.False(target.IsLocal);
    }

    [Fact]
    public void Local_write_is_allowed_without_flag()
    {
        var connectionString = "Host=127.0.0.1;Database=veyra_dev;Username=postgres;Password=x";

        var target = EnvironmentGuard.EnsureWriteAllowed(connectionString, allowRemoteWrite: false);

        Assert.True(target.IsLocal);
    }

    [Fact]
    public void Empty_connection_string_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => EnvironmentGuard.Describe(""));
    }
}
