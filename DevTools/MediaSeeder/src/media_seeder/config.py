"""Configuration loading and validation.

All byte values in configuration are explicit bytes (1 GiB = 1024 ** 3 bytes).
"""

from __future__ import annotations

from dataclasses import dataclass, field
from pathlib import Path
from typing import Any

import yaml

GIB = 1024 ** 3
MIB = 1024 ** 2


class ConfigError(ValueError):
    """Raised when configuration files are missing or invalid."""


@dataclass(frozen=True)
class TargetConfig:
    regular: int
    short: int

    def for_type(self, content_type: str) -> int:
        return self.regular if content_type == "Video" else self.short


@dataclass(frozen=True)
class DurationLimits:
    video_min_seconds: float
    video_max_seconds: float
    short_max_seconds: float


@dataclass(frozen=True)
class ResolutionRules:
    min_short_side: int
    short_aspect_min: float
    short_aspect_max: float


@dataclass(frozen=True)
class DownloadSettings:
    concurrency: int
    max_retries: int
    retry_backoff_seconds: float
    timeout_seconds: float
    chunk_bytes: int


@dataclass(frozen=True)
class SearchQuery:
    topic: str
    category: str
    query: str
    source: str = "wikimedia"
    limit: int = 30


@dataclass(frozen=True)
class SearchSettings:
    per_query_limit: int
    regular: tuple[SearchQuery, ...]
    short: tuple[SearchQuery, ...]


@dataclass(frozen=True)
class AuthorSettings:
    count: int
    file: Path
    email_domain: str


@dataclass(frozen=True)
class CategoryRule:
    category: str
    keywords: tuple[str, ...]


@dataclass(frozen=True)
class Settings:
    root: Path
    data_root: Path
    media_root: Path
    manifests_root: Path
    reports_root: Path
    cache_root: Path
    max_library_bytes: int
    max_file_bytes: dict[str, int]
    targets: TargetConfig
    durations: DurationLimits
    resolutions: ResolutionRules
    download: DownloadSettings
    ffprobe_path: str
    user_agent: str
    authors: AuthorSettings
    categories: tuple[CategoryRule, ...]
    manifest_version: int
    batch_id: str
    search: SearchSettings
    creators_pool: tuple[dict[str, str], ...] = field(default_factory=tuple)

    @property
    def partial_root(self) -> Path:
        return self.cache_root / "partial"

    def category_names(self) -> set[str]:
        return {rule.category for rule in self.categories}


def _require(mapping: dict[str, Any], key: str, context: str) -> Any:
    if key not in mapping:
        raise ConfigError(f"Missing required setting '{key}' in {context}")
    return mapping[key]


def _positive_int(value: Any, name: str) -> int:
    if not isinstance(value, int) or isinstance(value, bool) or value <= 0:
        raise ConfigError(f"'{name}' must be a positive integer")
    return value


def load_categories(path: Path) -> tuple[CategoryRule, ...]:
    if not path.exists():
        raise ConfigError(f"Categories config not found: {path}")
    raw = yaml.safe_load(path.read_text(encoding="utf-8")) or {}
    rules = raw.get("categories")
    if not isinstance(rules, list) or not rules:
        raise ConfigError("categories.yaml must define a non-empty 'categories' list")

    result: list[CategoryRule] = []
    for index, item in enumerate(rules):
        if not isinstance(item, dict) or not item.get("category") or not isinstance(item.get("keywords"), list):
            raise ConfigError(f"Invalid category rule at index {index}")
        keywords = tuple(str(keyword).strip().lower() for keyword in item["keywords"] if str(keyword).strip())
        if not keywords:
            raise ConfigError(f"Category rule '{item['category']}' has no keywords")
        result.append(CategoryRule(category=str(item["category"]), keywords=keywords))
    return tuple(result)


def load_creators_pool(path: Path) -> tuple[dict[str, str], ...]:
    if not path.exists():
        raise ConfigError(f"Creators pool not found: {path}")
    raw = yaml.safe_load(path.read_text(encoding="utf-8")) or {}
    creators = raw.get("creators")
    if not isinstance(creators, list) or not creators:
        raise ConfigError("creators.yaml must define a non-empty 'creators' list")

    required = ("id", "username", "displayName", "slug", "description")
    seen_usernames: set[str] = set()
    pool: list[dict[str, str]] = []
    for index, item in enumerate(creators):
        if not isinstance(item, dict):
            raise ConfigError(f"Invalid creator at index {index}")
        for key in required:
            if not item.get(key) or not isinstance(item[key], str):
                raise ConfigError(f"Creator at index {index} is missing '{key}'")
        username = item["username"].strip().lower()
        if username in seen_usernames:
            raise ConfigError(f"Duplicate creator username '{username}'")
        seen_usernames.add(username)
        pool.append({key: item[key].strip() for key in required})
    return tuple(pool)


def load_settings(config_dir: Path, root: Path | None = None) -> Settings:
    """Load settings.yaml, categories.yaml and creators.yaml relative to config_dir."""

    config_dir = config_dir.resolve()
    root = (root or config_dir.parent).resolve()
    settings_path = config_dir / "settings.yaml"
    if not settings_path.exists():
        raise ConfigError(f"Settings file not found: {settings_path}")
    raw = yaml.safe_load(settings_path.read_text(encoding="utf-8")) or {}

    library = _require(raw, "library", "settings.yaml")
    targets_raw = _require(library, "targets", "library")
    durations_raw = _require(library, "durations", "library")
    resolutions_raw = _require(library, "resolutions", "library")
    download_raw = _require(library, "download", "library")

    max_bytes_raw = library.get("maxFileBytes", {})
    max_file_bytes = {
        "Video": _positive_int(max_bytes_raw.get("Video", 256 * MIB), "maxFileBytes.Video"),
        "Short": _positive_int(max_bytes_raw.get("Short", 128 * MIB), "maxFileBytes.Short"),
    }

    targets = TargetConfig(
        regular=_positive_int(targets_raw.get("Video", 35), "targets.Video"),
        short=_positive_int(targets_raw.get("Short", 15), "targets.Short"),
    )
    durations = DurationLimits(
        video_min_seconds=float(durations_raw.get("videoMinSeconds", 60)),
        video_max_seconds=float(durations_raw.get("videoMaxSeconds", 300)),
        short_max_seconds=float(durations_raw.get("shortMaxSeconds", 180)),
    )
    if not (0 < durations.video_min_seconds < durations.video_max_seconds):
        raise ConfigError("Invalid regular video duration limits")
    if durations.short_max_seconds <= 0:
        raise ConfigError("shortMaxSeconds must be positive")

    resolutions = ResolutionRules(
        min_short_side=_positive_int(resolutions_raw.get("minShortSide", 720), "resolutions.minShortSide"),
        short_aspect_min=float(resolutions_raw.get("shortAspectMin", 0.5)),
        short_aspect_max=float(resolutions_raw.get("shortAspectMax", 0.68)),
    )
    if not (0 < resolutions.short_aspect_min < resolutions.short_aspect_max < 1):
        raise ConfigError("Invalid Shorts aspect ratio limits")

    download = DownloadSettings(
        concurrency=_positive_int(download_raw.get("concurrency", 2), "download.concurrency"),
        max_retries=_positive_int(download_raw.get("maxRetries", 3), "download.maxRetries"),
        retry_backoff_seconds=float(download_raw.get("retryBackoffSeconds", 2)),
        timeout_seconds=float(download_raw.get("timeoutSeconds", 60)),
        chunk_bytes=_positive_int(download_raw.get("chunkBytes", MIB), "download.chunkBytes"),
    )

    data_root = (root / str(library.get("root", "data"))).resolve()
    authors_raw = _require(raw, "authors", "settings.yaml")
    authors_file = (root / str(authors_raw.get("file", "config/creators.yaml"))).resolve()
    categories_file = (root / str(_require(raw, "categories", "settings.yaml").get("file", "config/categories.yaml"))).resolve()

    categories = load_categories(categories_file)
    creators_pool = load_creators_pool(authors_file)
    author_count = _positive_int(authors_raw.get("count", 22), "authors.count")
    if author_count > len(creators_pool):
        raise ConfigError(f"authors.count={author_count} exceeds creators pool size {len(creators_pool)}")
    if author_count < 1:
        raise ConfigError("authors.count must be at least 1")

    manifest_raw = _require(raw, "manifest", "settings.yaml")
    search_raw = _require(raw, "search", "settings.yaml")

    def parse_queries(items: Any, kind: str) -> tuple[SearchQuery, ...]:
        if not isinstance(items, list) or not items:
            raise ConfigError(f"search.{kind} must be a non-empty list")
        parsed: list[SearchQuery] = []
        for index, item in enumerate(items):
            if not isinstance(item, dict) or not item.get("topic") or not item.get("category") or not item.get("query"):
                raise ConfigError(f"Invalid search.{kind} item at index {index}")
            category = str(item["category"])
            if category not in {rule.category for rule in categories}:
                raise ConfigError(f"Search topic '{item['topic']}' references unknown category '{category}'")
            parsed.append(SearchQuery(
                topic=str(item["topic"]),
                category=category,
                query=str(item["query"]),
                source=str(item.get("source", "wikimedia")),
                limit=int(item.get("limit", search_raw.get("perQueryLimit", 30))),
            ))
        return tuple(parsed)

    search = SearchSettings(
        per_query_limit=_positive_int(search_raw.get("perQueryLimit", 30), "search.perQueryLimit"),
        regular=parse_queries(_require(search_raw, "regular", "search"), "regular"),
        short=parse_queries(_require(search_raw, "short", "search"), "short"),
    )

    return Settings(
        root=root,
        data_root=data_root,
        media_root=data_root / "media",
        manifests_root=data_root / "manifests",
        reports_root=data_root / "reports",
        cache_root=data_root / "cache",
        max_library_bytes=_positive_int(library.get("maxBytes", 8 * GIB), "library.maxBytes"),
        max_file_bytes=max_file_bytes,
        targets=targets,
        durations=durations,
        resolutions=resolutions,
        download=download,
        ffprobe_path=str(raw.get("ffprobePath", "ffprobe")),
        user_agent=str(raw.get("userAgent", "VeyraDevMediaSeeder/0.1 (local development tooling)")),
        authors=AuthorSettings(
            count=author_count,
            file=authors_file,
            email_domain=str(authors_raw.get("emailDomain", "seed.veyra.local")),
        ),
        categories=categories,
        manifest_version=int(manifest_raw.get("version", 1)),
        batch_id=str(manifest_raw.get("batchId", "veyra-dev")),
        search=search,
        creators_pool=creators_pool,
    )
