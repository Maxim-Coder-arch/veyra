using Npgsql;

namespace BackendSeeder;

public sealed class DatabaseTarget
{
    public required string Host { get; init; }
    public required string Database { get; init; }
    public required bool IsLocal { get; init; }

    public string Describe() => $"{Host}/{Database}";
}

public sealed class ProductionGuardException : Exception
{
    public ProductionGuardException(string message) : base(message)
    {
    }
}

/// <summary>
/// Защита от записи в БД, которую нельзя достоверно считать dev/test.
/// Разрешаем запись только на localhost либо при явном подтверждении пользователя.
/// </summary>
public static class EnvironmentGuard
{
    private static readonly HashSet<string> LocalHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "localhost", "127.0.0.1", "::1", "host.docker.internal"
    };

    public static DatabaseTarget Describe(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Не настроена строка подключения DefaultConnection");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var host = builder.Host ?? string.Empty;
        var database = builder.Database ?? string.Empty;
        return new DatabaseTarget
        {
            Host = host,
            Database = database,
            IsLocal = LocalHosts.Contains(host)
        };
    }

    /// <summary>Бросает исключение, если БД удалённая и пользователь не подтвердил, что это не production.</summary>
    public static DatabaseTarget EnsureWriteAllowed(string connectionString, bool allowRemoteWrite)
    {
        var target = Describe(connectionString);
        if (!target.IsLocal && !allowRemoteWrite)
        {
            throw new ProductionGuardException(
                $"Строка подключения указывает на удалённую БД {target.Describe()}. " +
                "Автоматически установить, что это не production, невозможно. " +
                "Запись остановлена. Запустите команду с флагом --allow-remote-write только после подтверждения, " +
                "что выбранная БД предназначена для dev/test.");
        }

        return target;
    }
}
