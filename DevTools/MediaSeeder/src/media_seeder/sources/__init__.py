from media_seeder.config import Settings
from media_seeder.http import HttpClient
from media_seeder.sources.base import MediaSource, SourceRegistry
from media_seeder.sources.blender import BlenderOpenMoviesSource
from media_seeder.sources.wikimedia import WikimediaCommonsSource


def create_registry(settings: Settings, client: HttpClient | None = None) -> SourceRegistry:
    client = client or HttpClient(
        settings.user_agent,
        timeout=settings.download.timeout_seconds,
        max_retries=settings.download.max_retries,
        backoff=settings.download.retry_backoff_seconds,
    )
    return SourceRegistry({
        "wikimedia": WikimediaCommonsSource(settings, client),
        "blender": BlenderOpenMoviesSource(settings, client),
    })


__all__ = ["MediaSource", "SourceRegistry", "create_registry"]
