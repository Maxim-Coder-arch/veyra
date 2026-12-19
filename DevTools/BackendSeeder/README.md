# BackendSeeder

Наполнение dev/test-БД Veyra данными из манифестов MediaSeeder. Использует
существующую архитектуру Backend: `AuthHelper.RegisterAsync` для авторов,
Multipart Upload flow (`VideoUploadHelper`) для загрузки видео, воркер
FFmpeg/локальную обработку для перехода в `Ready`, публикацию через
`VideoHelper.UpdateMyAsync` и активность через `VideoPlaybackHelper`,
`VideoReactionHelper` и `CommentHelper`.

Миграции EF не создаются и не применяются: инструмент работает только с уже
существующей схемой БД.

## Требования

- .NET SDK (цель `net9.0`)
- доступ к БД Backend (строка `ConnectionStrings:DefaultConnection` из
  `appsettings.json`, `appsettings.Local.json`, user secrets `veyra-backend`
  или переменных окружения)
- для реальной обработки — FFmpeg/FFprobe и воркер Backend либо флаг
  `--process-local`
- манифесты и файлы, подготовленные MediaSeeder

## Команды

Запуск из корня репозитория:

```bash
dotnet run --project DevTools/BackendSeeder -- <команда> [параметры]
```

| Команда | Что делает |
| --- | --- |
| `validate` | проверяет манифесты, файлы и категории в БД (только чтение) |
| `import` | создаёт/находит авторов, загружает видео через Multipart Upload, ждёт `Ready` и публикует |
| `activity` | создаёт просмотры, реакции и комментарии для готовых видео |
| `report` | формирует сводку JSON в `state/report.json` |
| `run` | `validate` + `import` + `activity` + `report` |

Параметры:

- `--media-seeder <path>` — корень MediaSeeder (по умолчанию определяется
  автоматически от корня репозитория);
- `--state <path>` — файл состояния (`state/seeder-state.json` по умолчанию);
- `--report <path>` — файл отчёта (`state/report.json` по умолчанию);
- `--batch <id>` — ожидаемый `batchId` манифеста;
- `--allow-remote-write` — подтверждение, что удалённая БД является dev/test;
- `--process-local` — обрабатывать задания FFmpeg локально;
- `--wait-seconds <n>` — сколько секунд ждать перехода в `Ready` (по умолчанию 0);
- `--poll-seconds <n>` — интервал опроса статуса (по умолчанию 10);
- `--limit <n>` — ограничить число загружаемых видео за запуск;
- `--only-creators` — ограничиться авторами;
- `--no-activity` — в `run` пропустить активность;
- `--views`, `--likes`, `--comments <n>` — фиксированное количество активности на видео.

## Безопасность

- Запись в БД разрешена только для `localhost`/`127.0.0.1`/`::1`. Для любого
  другого хоста (`import`, `activity`, `run`) нужно явно передать
  `--allow-remote-write`, иначе инструмент останавливается с кодом 3 и
  сообщением о проверке, что БД не production. `validate` и `report` только
  читают данные.
- Пароли авторов генерируются случайно на лету и не сохраняются и не
  логируются; в `state` хранятся только id, username и статусы.
- Секреты подключения (строки подключения, JWT-ключи, S3-ключи) не выводятся
  в лог и не записываются в отчёт — только `host/database`.

## Идемпотентность и resume

- Авторы ищутся в БД по email/username, затем по сохранённому в state id;
  существующие не дублируются.
- Видео пропускаются, если они уже есть в state (`ready`, `published`,
  `processing`, `uploaded`, `failed`) или в БД (совпадение автора, названия,
  типа контента и размера файла) — повторный запуск не создаёт дублей.
- Незавершённая multipart-сессия продолжается, если она ещё активна; при
  ошибке сессия отменяется, а статус помечается `failed` с текстом ошибки.
- Чужие пользователи, каналы и видео не изменяются и не удаляются.
- State и отчёт пишутся в `DevTools/BackendSeeder/state/` (игнорируется Git);
  удаление state безопасно — инструмент восстановит привязки по БД.

## Тесты

```bash
dotnet test DevTools/BackendSeeder.Tests
```

Тесты используют EF InMemory и тестовое хранилище частей (`TestMediaStorage`),
проверяют валидатор манифестов, guard удалённой записи, state и полный цикл
`import` → публикация → `activity` → `report` с идемпотентностью.
