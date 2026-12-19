"""Resumable, budget-aware media downloader with ffprobe validation."""

from __future__ import annotations

import hashlib
import os
import threading
import time
from dataclasses import dataclass
from pathlib import Path
from typing import Callable, Literal

from media_seeder.config import Settings
from media_seeder.downloader.budget import LibraryBudget
from media_seeder.downloader.storage import StateStore, utc_now
from media_seeder.http import HttpClient, HttpError
from media_seeder.metadata.ffprobe import ProbeError, probe_file
from media_seeder.metadata.validation import validate_metadata
from media_seeder.models import LibraryItem, ProbeMetadata, VideoCandidate

EXTENSION_BY_FORMAT = {"webm": "webm", "mp4": "mp4", "mov": "mov", "mkv": "mkv"}


@dataclass
class DownloadOutcome:
    status: Literal["downloaded", "skipped", "failed"]
    candidate_id: str
    reason: str | None = None
    item: LibraryItem | None = None
    bytes_downloaded: int = 0


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def replace_with_retry(source: Path, target: Path, attempts: int = 6, delay: float = 0.5) -> None:
    """os.replace with retries: on Windows sync tools (e.g. OneDrive) may briefly lock files."""

    for attempt in range(attempts):
        try:
            os.replace(source, target)
            return
        except PermissionError:
            if attempt == attempts - 1:
                raise
            time.sleep(delay * (attempt + 1))


class Downloader:
    def __init__(
        self,
        settings: Settings,
        client: HttpClient,
        store: StateStore,
        budget: LibraryBudget,
        probe: Callable[[Path], ProbeMetadata] | None = None,
    ) -> None:
        self.settings = settings
        self.client = client
        self.store = store
        self.budget = budget
        self.probe = probe or (lambda path: probe_file(path, settings.ffprobe_path))
        self._library_lock = threading.Lock()

    def _expected_size(self, candidate: VideoCandidate) -> int | None:
        if candidate.claimed_size_bytes:
            return candidate.claimed_size_bytes
        try:
            response = self.client.open(candidate.download_url, method="HEAD")
            try:
                header = response.headers.get("Content-Length")
                if header and header.isdigit():
                    return int(header)
            finally:
                response.close()
        except HttpError:
            return None
        return None

    def _stream_to_file(self, candidate: VideoCandidate, partial: Path, limit_bytes: int) -> tuple[int, bool]:
        """Download into partial file. Returns (bytes written this run, completed)."""

        existing = partial.stat().st_size if partial.exists() else 0
        headers = {"Range": f"bytes={existing}-"} if existing > 0 else {}
        last_error: Exception | None = None
        for attempt in range(self.settings.download.max_retries + 1):
            try:
                response = self.client.open(candidate.download_url, headers=headers)
                try:
                    status = getattr(response, "status", 200)
                    if status == 416 and existing > 0:
                        return 0, True
                    mode = "ab" if status == 206 and existing > 0 else "wb"
                    if mode == "wb":
                        existing = 0
                    written = 0
                    with partial.open(mode) as handle:
                        while True:
                            chunk = response.read(self.settings.download.chunk_bytes)
                            if not chunk:
                                break
                            handle.write(chunk)
                            written += len(chunk)
                            if existing + written > limit_bytes:
                                raise ValueError(
                                    f"file exceeds allowed size limit ({limit_bytes} bytes)"
                                )
                    return written, True
                finally:
                    response.close()
            except ValueError:
                raise
            except HttpError as error:
                last_error = error
                if error.status == 416 and existing > 0:
                    return 0, True
                if attempt < self.settings.download.max_retries:
                    time.sleep(self.settings.download.retry_backoff_seconds * (attempt + 1))
                    headers = {"Range": f"bytes={partial.stat().st_size}-"} if partial.exists() and partial.stat().st_size > 0 else {}
                    existing = partial.stat().st_size if partial.exists() else 0
                    continue
                break
        raise last_error or HttpError(f"Failed to download {candidate.download_url}")

    def download(self, candidate: VideoCandidate) -> DownloadOutcome:
        if any(item.candidate.id == candidate.id for item in self.store.load_library()):
            return DownloadOutcome("skipped", candidate.id, "already in library")

        content_type = candidate.content_type
        max_file = self.settings.max_file_bytes[content_type]
        partial = self.settings.partial_root / f"{candidate.id}.part"
        partial.parent.mkdir(parents=True, exist_ok=True)
        initial_partial = partial.stat().st_size if partial.exists() else 0

        expected = self._expected_size(candidate) or max_file
        if expected > max_file:
            return DownloadOutcome("skipped", candidate.id, f"claimed size {expected} exceeds per-file limit {max_file}")
        if not self.budget.try_reserve(expected):
            return DownloadOutcome("skipped", candidate.id, "library budget exhausted")

        completed = False
        try:
            written, completed = self._stream_to_file(candidate, partial, limit_bytes=max_file)
            if not completed:
                raise HttpError("download did not complete")

            metadata = self.probe(partial)
            issues = validate_metadata(metadata, content_type, self.settings)
            if issues:
                partial.unlink(missing_ok=True)
                self.budget.adjust_used(-initial_partial)
                self.budget.release(expected)
                return DownloadOutcome("skipped", candidate.id, "; ".join(issues))

            # The reservation was based on the claimed size; verify the real size fits the budget.
            if metadata.size_bytes > self.budget.remaining_bytes + expected:
                partial.unlink(missing_ok=True)
                self.budget.adjust_used(-initial_partial)
                self.budget.release(expected)
                return DownloadOutcome("skipped", candidate.id, "library budget exhausted")

            extension = EXTENSION_BY_FORMAT[metadata.format]
            target_dir = self.settings.media_root / ("shorts" if content_type == "Short" else "videos")
            target_dir.mkdir(parents=True, exist_ok=True)
            target = target_dir / f"{candidate.id}.{extension}"
            replace_with_retry(partial, target)
            actual_size = target.stat().st_size
            self.budget.adjust_used(actual_size - initial_partial)
            self.budget.release(expected)

            item = LibraryItem(
                candidate=candidate,
                file=target.relative_to(self.settings.root).as_posix(),
                sha256=sha256_file(target),
                metadata=metadata,
                validated_at=utc_now(),
            )
            with self._library_lock:
                library = self.store.load_library()
                library = [existing for existing in library if existing.candidate.id != candidate.id]
                library.append(item)
                self.store.save_library(library)
            return DownloadOutcome("downloaded", candidate.id, item=item, bytes_downloaded=written)
        except ProbeError as error:
            partial.unlink(missing_ok=True)
            self.budget.adjust_used(-initial_partial)
            self.budget.release(expected)
            return DownloadOutcome("skipped", candidate.id, f"ffprobe rejected file: {error}")
        except ValueError as error:
            partial.unlink(missing_ok=True)
            self.budget.adjust_used(-initial_partial)
            self.budget.release(expected)
            return DownloadOutcome("skipped", candidate.id, str(error))
        except HttpError as error:
            current_partial = partial.stat().st_size if partial.exists() else 0
            self.budget.adjust_used(current_partial - initial_partial)
            self.budget.release(expected)
            return DownloadOutcome("failed", candidate.id, str(error))
        except OSError as error:
            current_partial = partial.stat().st_size if partial.exists() else 0
            self.budget.adjust_used(current_partial - initial_partial)
            self.budget.release(expected)
            return DownloadOutcome("failed", candidate.id, f"filesystem error: {error}")
