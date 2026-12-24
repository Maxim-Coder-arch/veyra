using Backend.Application;
using Backend.Application.Helpers;
using Backend.Infrastructure;
using BackendSeeder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

SeederOptions options;
try
{
    options = SeederOptions.Parse(args);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка параметров: {ex.Message}");
    SeederOptions.PrintHelp();
    return 2;
}

if (options.Help || args.Length == 0)
{
    SeederOptions.PrintHelp();
    return args.Length == 0 && !options.Help ? 2 : 0;
}

var knownCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "validate", "import", "activity", "report", "run"
};
if (!knownCommands.Contains(options.Command))
{
    Console.Error.WriteLine($"Неизвестная команда: {options.Command}");
    SeederOptions.PrintHelp();
    return 2;
}

var repoRoot = FindRepoRoot();
if (string.IsNullOrWhiteSpace(options.MediaSeederRoot))
{
    if (repoRoot == null)
    {
        Console.Error.WriteLine("Не удалось определить корень репозитория. Укажите --media-seeder <path>.");
        return 2;
    }

    options.MediaSeederRoot = Path.Combine(repoRoot, "DevTools", "MediaSeeder");
}

options.MediaSeederRoot = Path.GetFullPath(options.MediaSeederRoot);
if (!File.Exists(Path.Combine(options.MediaSeederRoot, "config", "settings.yaml")))
{
    Console.Error.WriteLine($"Не найден MediaSeeder по пути {options.MediaSeederRoot} (ожидается config/settings.yaml).");
    return 2;
}

var seederRoot = repoRoot != null
    ? Path.Combine(repoRoot, "DevTools", "BackendSeeder")
    : Path.Combine(options.MediaSeederRoot, "..", "BackendSeeder");
var stateDirectory = Path.Combine(Path.GetFullPath(seederRoot), "state");
if (string.IsNullOrWhiteSpace(options.StatePath))
{
    options.StatePath = Path.Combine(stateDirectory, "seeder-state.json");
}

if (string.IsNullOrWhiteSpace(options.ReportPath))
{
    options.ReportPath = Path.Combine(stateDirectory, "report.json");
}

IConfiguration configuration;
try
{
    configuration = new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: true)
        .AddJsonFile(Path.Combine(Path.GetFullPath(seederRoot), "appsettings.Local.json"), optional: true)
        .AddUserSecrets(typeof(AuthHelper).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка конфигурации: {ex.Message}");
    return 2;
}

var services = new ServiceCollection();
services.AddLogging(builder =>
{
    builder.AddSimpleConsole(console => console.SingleLine = true);
    builder.SetMinimumLevel(LogLevel.Warning);
});
services.AddApplication();
services.AddInfrastructure(configuration);
services.AddSingleton<IConfiguration>(configuration);
services.AddSingleton(options);
services.AddSingleton(new StateStore(options.StatePath));
services.AddSingleton<IPartUploader>(new HttpPartUploader());
services.AddSingleton<SeedRunner>();

try
{
    using var provider = services.BuildServiceProvider();
    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
        Console.WriteLine("Остановка по Ctrl+C...");
    };

    var runner = provider.GetRequiredService<SeedRunner>();
    return options.Command.ToLowerInvariant() switch
    {
        "validate" => await runner.ValidateAsync(cancellation.Token),
        "import" => await runner.ImportAsync(cancellation.Token),
        "activity" => await runner.ActivityAsync(cancellation.Token),
        "report" => await runner.ReportAsync(cancellation.Token),
        "run" => await runner.RunAsync(cancellation.Token),
        _ => 2
    };
}
catch (ProductionGuardException ex)
{
    Console.Error.WriteLine($"ЗАЩИТА: {ex.Message}");
    return 3;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Операция отменена.");
    return 130;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка: {ex.Message}");
    return 1;
}

static string? FindRepoRoot()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(start);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DevTools", "MediaSeeder", "config", "settings.yaml")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }
    }

    return null;
}
