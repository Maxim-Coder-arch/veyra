"""Source abstraction. Adding a new source means adding a subclass and registering it."""

from __future__ import annotations

from abc import ABC, abstractmethod
from typing import Literal

from media_seeder.config import SearchQuery, Settings
from media_seeder.http import HttpClient
from media_seeder.models import VideoCandidate

ContentType = Literal["Video", "Short"]


class MediaSource(ABC):
    name: str

    def __init__(self, settings: Settings, client: HttpClient) -> None:
        self.settings = settings
        self.client = client

    @abstractmethod
    def search(self, query: SearchQuery, content_type: ContentType, limit: int) -> list[VideoCandidate]:
        """Return candidates for a configured search query."""


class SourceRegistry:
    def __init__(self, sources: dict[str, MediaSource]) -> None:
        self._sources = sources

    def get(self, name: str) -> MediaSource:
        if name not in self._sources:
            raise KeyError(f"Unknown media source '{name}'. Available: {', '.join(sorted(self._sources))}")
        return self._sources[name]

    def names(self) -> list[str]:
        return sorted(self._sources)
