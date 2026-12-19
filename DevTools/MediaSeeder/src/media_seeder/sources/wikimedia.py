"""Wikimedia Commons source.

Uses the public MediaWiki API. Only files with an explicit free license
(Creative Commons / public domain) are accepted.
"""

from __future__ import annotations

import hashlib
import html
import re
import urllib.parse
from typing import Any, Literal

from media_seeder.config import SearchQuery, Settings
from media_seeder.http import HttpClient
from media_seeder.matching import category_rule, matches_category
from media_seeder.models import VideoCandidate
from media_seeder.sources.base import MediaSource

API_URL = "https://commons.wikimedia.org/w/api.php"
FILE_PAGE = "https://commons.wikimedia.org/wiki/"
TAG_RE = re.compile(r"<[^>]+>")
ALLOWED_LICENSE_PREFIXES = ("cc", "public domain", "pd", "cc0")


def clean_text(value: str | None, limit: int = 1000) -> str:
    if not value:
        return ""
    text = TAG_RE.sub(" ", value)
    text = html.unescape(text)
    text = re.sub(r"\s+", " ", text).strip()
    return text[:limit]


def is_allowed_license(license_name: str | None) -> bool:
    if not license_name:
        return False
    normalized = license_name.strip().lower()
    if any(word in normalized for word in ("fair use", "non-free", "all rights reserved")):
        return False
    return any(normalized.startswith(prefix) or prefix in normalized for prefix in ALLOWED_LICENSE_PREFIXES)


def stable_id(prefix: str, value: str) -> str:
    digest = hashlib.sha1(value.encode("utf-8")).hexdigest()[:10]
    return f"{prefix}-{digest}"


def pick_download_url(video_info: dict[str, Any], max_file_bytes: int) -> tuple[str, int | None, str]:
    """Prefer the original 1080p-or-smaller file; otherwise use an official 1080p/720p transcode.

    Wikimedia originals can be 4K and hundreds of megabytes; the official VP9 transcodes keep
    the library within its size budget without any local trimming or re-encoding.
    """

    original_url = str(video_info.get("url") or "").split("?")[0]
    original_size = video_info.get("size")
    original_width = int(video_info.get("width") or 0)
    original_height = int(video_info.get("height") or 0)
    original_fits = (
        original_url
        and (not isinstance(original_size, int) or original_size <= max_file_bytes)
        and max(original_width, original_height) <= 1920
    )
    if original_fits:
        return original_url, original_size if isinstance(original_size, int) else None, "original"

    derivatives = video_info.get("derivatives") or []
    candidates: list[tuple[int, str, str]] = []
    for derivative in derivatives:
        url = str(derivative.get("src") or "").split("?")[0]
        width = derivative.get("width") or 0
        height = derivative.get("height") or 0
        mime = str(derivative.get("type") or "video/webm")
        if not url or "vp9" not in url and "vp9" not in str(derivative.get("transcodekey", "")):
            continue
        candidates.append((int(min(width, height)), url, mime))
    if candidates:
        candidates.sort(reverse=True)
        best = next((item for item in candidates if item[0] <= 1080), candidates[0])
        return best[1], None, best[2]

    return original_url, original_size if isinstance(original_size, int) else None, "original"


class WikimediaCommonsSource(MediaSource):
    name = "Wikimedia Commons"

    def __init__(self, settings: Settings, client: HttpClient) -> None:
        super().__init__(settings, client)

    def _api(self, params: dict[str, Any]) -> dict[str, Any]:
        payload = {"action": "query", "format": "json", **params}
        return self.client.get_json(API_URL, payload)

    def fetch_info(self, titles: list[str]) -> list[dict[str, Any]]:
        pages: list[dict[str, Any]] = []
        for index in range(0, len(titles), 20):
            chunk = titles[index:index + 20]
            payload = self._api({
                "titles": "|".join(chunk),
                "prop": "videoinfo",
                "viprop": "url|size|mime|derivatives|extmetadata",
            })
            pages.extend((payload.get("query") or {}).get("pages", {}).values())
        return [page for page in pages if page.get("videoinfo")]

    def search(self, query: SearchQuery, content_type: Literal["Video", "Short"], limit: int) -> list[VideoCandidate]:
        search_payload = self._api({
            "list": "search",
            "srsearch": f"{query.query} filemime:video/webm",
            "srnamespace": "6",
            "srlimit": str(min(max(limit, 1), 50)),
        })
        titles = [item["title"] for item in (search_payload.get("query") or {}).get("search", []) if item.get("title")]
        if not titles:
            return []
        pages = self.fetch_info(titles)
        result: list[VideoCandidate] = []
        for page in pages:
            candidate = self._to_candidate(page, query, content_type)
            if candidate is not None:
                result.append(candidate)
        return result

    def fetch_titles(self, titles: list[str], query: SearchQuery, content_type: Literal["Video", "Short"]) -> list[VideoCandidate]:
        pages = self.fetch_info(titles)
        result = []
        for page in pages:
            candidate = self._to_candidate(page, query, content_type)
            if candidate is not None:
                result.append(candidate)
        return result

    def _to_candidate(
        self,
        page: dict[str, Any],
        query: SearchQuery,
        content_type: Literal["Video", "Short"],
    ) -> VideoCandidate | None:
        video_info = (page.get("videoinfo") or [{}])[0]
        metadata = video_info.get("extmetadata") or {}
        license_name = clean_text((metadata.get("LicenseShortName") or {}).get("value"), 100)
        if not is_allowed_license(license_name):
            return None

        duration = video_info.get("duration")
        width = video_info.get("width")
        height = video_info.get("height")
        if not isinstance(duration, (int, float)) or not width or not height:
            return None

        rules = self.settings
        if content_type == "Video":
            if not (rules.durations.video_min_seconds <= duration <= rules.durations.video_max_seconds):
                return None
        else:
            if duration > rules.durations.short_max_seconds:
                return None
            if height <= width:
                return None
            aspect = width / height
            if not (rules.resolutions.short_aspect_min <= aspect <= rules.resolutions.short_aspect_max):
                return None

        if min(int(width), int(height)) < rules.resolutions.min_short_side:
            return None

        max_file_bytes = rules.max_file_bytes[content_type]
        download_url, size_bytes, _ = pick_download_url(video_info, max_file_bytes)
        if not download_url:
            return None

        title = clean_text((metadata.get("ObjectName") or {}).get("value"), 200) or str(page.get("title", "")).removeprefix("File:")
        description = clean_text((metadata.get("ImageDescription") or {}).get("value"), 1000)
        author = clean_text((metadata.get("Artist") or {}).get("value"), 200) or clean_text((metadata.get("Credit") or {}).get("value"), 200) or "Wikimedia Commons contributor"
        license_url = clean_text((metadata.get("LicenseUrl") or {}).get("value"), 300)
        page_title = str(page.get("title", ""))
        page_url = FILE_PAGE + urllib.parse.quote(page_title.replace(" ", "_"), safe=":_()'-.,!~*")
        page_id = page.get("pageid") or page_title
        source_id = f"commons:{page_id}"
        if not description:
            description = f"{title} — {author} ({license_name})."

        # Only accept content whose own title/description really matches the Veyra category.
        rule = category_rule(rules, query.category)
        if rule is not None and not matches_category(f"{title} {description}", rule):
            return None

        attribution = f"«{title}» — {author}, {license_name}, Wikimedia Commons ({page_url})."
        return VideoCandidate(
            id=stable_id("wm", source_id),
            source=self.name,
            source_id=source_id,
            page_url=page_url,
            download_url=download_url,
            title=title,
            description=description,
            topic=query.topic,
            category=query.category,
            content_type=content_type,
            source_author=author,
            license=license_name,
            license_url=license_url,
            attribution=attribution,
            claimed_duration_seconds=float(duration),
            claimed_width=int(width),
            claimed_height=int(height),
            claimed_size_bytes=size_bytes,
            mime_type=str(video_info.get("mime") or "video/webm"),
        )
