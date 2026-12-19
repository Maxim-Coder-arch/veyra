# MediaSeeder

Инструмент для подготовки dev-набора медиа для Veyra: ищет свободные видео
(Wikimedia Commons, Blender Studio Open Movies), скачивает их в пределах
жёсткого лимита библиотеки, проверяет метаданные через FFprobe и формирует
JSON-манифесты для [BackendSeeder](../BackendSeeder/README.md).

MediaSeeder не работает с БД, S3 и не выполняет транскодирование — только
поиск, скачивание, проверка и манифесты. Реальные медиа, кэш, отчёты,
манифесты и `.env` не попадают в Git (см. `.gitignore`).

## Требования

- Python 3.12+
- FFmpeg/FFprobe в `PATH`
- сеть для доступа к источникам

Установка (из `DevTools/MediaSeeder`):

```bash
pip install -e ".[dev]"
```

## Команды

Все команды идемпотентны и принимают `--root <path>` (корень инструмента,
по умолчанию текущая папка).

```bash
# Поиск кандидатов и запись кэша data/cache/candidates.json
python -m media_seeder --root . search [--refresh] [--limit N] [--delay SEC]

# Скачивание подходящих кандидатов в пределах бюджета
python -m media_seeder --root . download [--type Video|Short] [--limit N]

# Проверка скачанных файлов (ffprobe + sha256 + правила набора)
python -m media_seeder --root . validate

# Построение манифестов data/manifests/{creators,videos,seed-batch}.json
python -m media_seeder --root . manifest

# Полный цикл: search -> download -> validate -> manifest
python -m media_seeder --root . run
```

Промежуточные данные:

- `data/media/videos`, `data/media/shorts` — скачанные файлы;
- `data/cache/library.json` — реестр скачанного (размеры, sha256, метаданные);
- `data/cache/partial` — временные файлы Range-докачки;
- `data/reports/last-run.json` — отчёт последнего запуска;
- `data/manifests` — результат для BackendSeeder.

## Конфигурация

- `config/settings.yaml` — лимит библиотеки (`maxBytes`, по умолчанию 8 GiB),
  лимиты размеров файлов, целевые количества (35 обычных видео 60–300 с и
  15 вертикальных Shorts до 180 с), минимальная короткая сторона 720p,
  допустимые пропорции Shorts, запросы по категориям, повторы, параллельность;
- `config/categories.yaml` — категории Veyra и ключевые слова для проверки
  соответствия контента категории;
- `config/creators.yaml` — авторы (username, slug, имя, описание) для
  `creators.json`; аватары и обложки не генерируются (`null`);
- `.env` — локальные переопределения (не коммитится, пример в `.env.example`).

Бюджет библиотеки учитывает уже скачанные файлы, файлы из других источников
в `data/media` и незавершённые загрузки в `data/cache/partial`. Перед
скачиванием размер кандидата сверяется с остатком бюджета; скачивание идёт
с докачкой через HTTP Range, при превышении бюджета после проверки файл
удаляется.

## Манифесты

Формат описан JSON-схемами в `schemas/` (Draft 2020-12), примеры — в
`examples/`. `manifest` валидирует результат по схемам и сверяет счётчики
`seed-batch.json` с фактическим содержимым. Категории и авторы реальные;
источник, лицензия и атрибуция сохраняются в манифесте и в описании видео.

Если подходящих кандидатов не хватает для целевых 35/15, `manifest`
завершается с предупреждением `target:Video`/`target:Short` и записывает
столько, сколько реально есть; недостача отражается в отчёте.

## Тесты

```bash
python -m pytest -q
```
