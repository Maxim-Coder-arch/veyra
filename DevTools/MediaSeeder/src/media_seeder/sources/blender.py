"""Blender Studio Open Movies source.

The films are Creative Commons licensed and mirrored on Wikimedia Commons, which
provides stable direct downloads and machine-readable license metadata.
"""

from __future__ import annotations

import urllib.parse
from typing import Literal

from media_seeder.config import SearchQuery
from media_seeder.http import HttpClient
from media_seeder.models import VideoCandidate
from media_seeder.sources.wikimedia import FILE_PAGE, WikimediaCommonsSource, stable_id

# Short open movies that fit the 1–5 minute regular video window.
CURATED_TITLES = (
    "File:Caminandes, Gran Dillama - Blender Foundation.webm",
    "File:Caminandes 3 - Llamigos - Blender Animated Short.webm",
    "File:Charge - Blender Open Movie-full movie.webm",
    "File:Coffee Run - Blender Open Movie-full movie.webm",
    "File:Glass Half - Blender Open Movie-full movie.webm",
    "File:HERO - Blender Open Movie-full movie.webm",
    "File:WING IT! - Blender Open Movie-full movie.webm",
    "File:The Daily Dweebs - Blender Open Movie-full movie.webm",
)


class BlenderOpenMoviesSource(WikimediaCommonsSource):
    name = "Blender Studio Open Movies"

    def __init__(self, settings, client: HttpClient) -> None:
        super().__init__(settings, client)

    def search(self, query: SearchQuery, content_type: Literal["Video", "Short"], limit: int) -> list[VideoCandidate]:
        if content_type != "Video":
            return []
        candidates = self.fetch_titles(list(CURATED_TITLES), query, content_type)
        for candidate in candidates:
            candidate.source = self.name
            candidate.id = stable_id("blender", candidate.source_id)
            candidate.attribution = (
                f"«{candidate.title}» — Blender Foundation, {candidate.license}, "
                f"Wikimedia Commons ({candidate.page_url})."
            )
            candidate.source_author = "Blender Foundation"
        return candidates[:limit]
