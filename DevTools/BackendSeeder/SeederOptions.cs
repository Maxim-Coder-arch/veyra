namespace BackendSeeder;

public sealed class SeederOptions
{
    public string Command { get; set; } = "run";
    public string MediaSeederRoot { get; set; } = string.Empty;
    public string StatePath { get; set; } = string.Empty;
    public string ReportPath { get; set; } = string.Empty;
    public string? BatchId { get; set; }
    public bool AllowRemoteWrite { get; set; }
    public bool ProcessLocal { get; set; }
    public bool NoActivity { get; set; }
    public bool OnlyCreators { get; set; }
    public int Limit { get; set; }
    public int WaitSeconds { get; set; } = 0;
    public int PollSeconds { get; set; } = 10;
    public int? Views { get; set; }
    public int? Likes { get; set; }
    public int? Comments { get; set; }
    public bool Help { get; set; }

    public static SeederOptions Parse(string[] args)
    {
        var options = new SeederOptions();
        var index = 0;
        if (args.Length > 0 && !args[0].StartsWith('-'))
        {
            options.Command = args[0].ToLowerInvariant();
            index = 1;
        }

        for (; index < args.Length; index++)
        {
            var arg = args[index];
            string NextValue()
            {
                if (index + 1 >= args.Length)
                {
                    throw new ArgumentException($"Для параметра {arg} не указано значение");
                }

                return args[++index];
            }

            switch (arg)
            {
                case "--media-seeder":
                    options.MediaSeederRoot = NextValue();
                    break;
                case "--state":
                    options.StatePath = NextValue();
                    break;
                case "--report":
                    options.ReportPath = NextValue();
                    break;
                case "--batch":
                    options.BatchId = NextValue();
                    break;
                case "--allow-remote-write":
                    options.AllowRemoteWrite = true;
                    break;
                case "--process-local":
                    options.ProcessLocal = true;
                    break;
                case "--no-activity":
                    options.NoActivity = true;
                    break;
                case "--only-creators":
                    options.OnlyCreators = true;
                    break;
                case "--limit":
                    options.Limit = int.Parse(NextValue());
                    break;
                case "--wait-seconds":
                    options.WaitSeconds = int.Parse(NextValue());
                    break;
                case "--poll-seconds":
                    options.PollSeconds = Math.Max(1, int.Parse(NextValue()));
                    break;
                case "--views":
                    options.Views = int.Parse(NextValue());
                    break;
                case "--likes":
                    options.Likes = int.Parse(NextValue());
                    break;
                case "--comments":
                    options.Comments = int.Parse(NextValue());
                    break;
                case "--help":
                case "-h":
                    options.Help = true;
                    break;
                default:
                    throw new ArgumentException($"Неизвестный параметр: {arg}");
            }
        }

        return options;
    }

    public static void PrintHelp()
    {
        Console.WriteLine("""
            BackendSeeder — наполнение dev-БД Veyra данными из манифестов MediaSeeder.

            Использование:
              dotnet run --project DevTools/BackendSeeder -- <команда> [параметры]

            Команды:
              validate   проверить манифесты, файлы и категории в БД (только чтение)
              import     создать авторов и загрузить видео через Multipart Upload, дождаться Ready и опубликовать
              activity   создать просмотры, реакции и комментарии для импортированных видео
              report     вывести сводку по импортированным данным
              run        validate + import + activity + report

            Параметры:
              --media-seeder <path>     корень MediaSeeder (по умолчанию определяется автоматически)
              --state <path>            файл состояния (по умолчанию DevTools/BackendSeeder/state/seeder-state.json)
              --report <path>           файл отчёта (по умолчанию state/report.json)
              --batch <id>              ожидаемый batchId манифеста
              --allow-remote-write      подтверждение, что удалённая БД не является production
              --process-local           обрабатывать задания FFmpeg локально, не дожидаясь воркера Backend
              --wait-seconds <n>        сколько секунд ждать перехода видео в Ready (по умолчанию 0 — не ждать)
              --poll-seconds <n>        интервал опроса статуса (по умолчанию 10)
              --limit <n>               ограничить количество загружаемых видео за запуск
              --only-creators           при импорте ограничиться авторами
              --no-activity             в команде run пропустить активность
              --views/--likes/--comments <n>  фиксированное количество активности на видео
              --help                    эта справка
            """);
    }
}
