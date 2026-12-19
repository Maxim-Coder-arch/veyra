from __future__ import annotations

from dataclasses import replace

from media_seeder.downloader.budget import LibraryBudget
from media_seeder.downloader.downloader import Downloader
from media_seeder.downloader.storage import StateStore
from media_seeder.http import HttpError
from media_seeder.models import ProbeMetadata, VideoCandidate


class FakeResponse:
    def __init__(self, payload: bytes, status: int = 200, headers: dict[str, str] | None = None) -> None:
        self._payload = payload
        self._position = 0
        self.status = status
        self.headers = headers or {}

    def read(self, size: int = -1) -> bytes:
        if size is None or size < 0:
            chunk = self._payload[self._position:]
            self._position = len(self._payload)
            return chunk
        chunk = self._payload[self._position:self._position + size]
        self._position += len(chunk)
        return chunk

    def close(self) -> None:
        pass


class FakeClient:
    def __init__(self, payload: bytes) -> None:
        self.payload = payload
        self.requests: list[tuple[str, dict[str, str], str]] = []

    def open(self, url: str, headers: dict[str, str] | None = None, method: str = "GET") -> FakeResponse:
        headers = headers or {}
        self.requests.append((url, dict(headers), method))
        if method == "HEAD":
            return FakeResponse(b"", headers={"Content-Length": str(len(self.payload))})
        range_header = headers.get("Range")
        if range_header and range_header.startswith("bytes="):
            start = int(range_header.removeprefix("bytes=").split("-", 1)[0])
            return FakeResponse(self.payload[start:], status=206)
        return FakeResponse(self.payload, status=200)


class FailingClient(FakeClient):
    def open(self, url: str, headers: dict[str, str] | None = None, method: str = "GET") -> FakeResponse:
        raise HttpError("HTTP 404", status=404)


def make_candidate(content_type: str = "Video", claimed_size: int | None = None) -> VideoCandidate:
    return VideoCandidate(
        id="wm-test1234",
        source="Wikimedia Commons",
        source_id="commons:1",
        page_url="https://commons.wikimedia.org/wiki/File:Test.webm",
        download_url="https://example.invalid/test.webm",
        title="Test video",
        description="Test description",
        topic="test",
        category="Путешествия",
        content_type=content_type,
        source_author="Author",
        license="CC BY 4.0",
        license_url="https://creativecommons.org/licenses/by/4.0",
        attribution="«Test video» — Author, CC BY 4.0.",
        claimed_size_bytes=claimed_size,
    )


def fake_probe(content_type: str = "Video"):
    def probe(path):
        if content_type == "Short":
            return ProbeMetadata(
                duration_seconds=45.0, width=1080, height=1920, orientation="portrait",
                format="webm", video_codec="vp9", audio_codec=None, has_audio=False,
                fps=30.0, size_bytes=path.stat().st_size,
            )
        return ProbeMetadata(
            duration_seconds=120.0, width=1920, height=1080, orientation="landscape",
            format="webm", video_codec="vp9", audio_codec="opus", has_audio=True,
            fps=30.0, size_bytes=path.stat().st_size,
        )

    return probe


def test_download_creates_file_and_library_item(tmp_settings):
    payload = b"x" * 100
    client = FakeClient(payload)
    store = StateStore(tmp_settings.data_root)
    budget = LibraryBudget(1000)
    downloader = Downloader(tmp_settings, client, store, budget, probe=fake_probe())

    outcome = downloader.download(make_candidate(claimed_size=100))
    assert outcome.status == "downloaded"
    assert outcome.bytes_downloaded == 100
    assert budget.used_bytes == 100
    assert budget.reserved_bytes == 0
    item = outcome.item
    assert item is not None
    assert item.file == "data/media/videos/wm-test1234.webm"
    assert (tmp_settings.root / item.file).read_bytes() == payload
    library = store.load_library()
    assert [entry.candidate.id for entry in library] == ["wm-test1234"]


def test_second_download_is_skipped(tmp_settings):
    payload = b"y" * 50
    store = StateStore(tmp_settings.data_root)
    budget = LibraryBudget(1000)
    downloader = Downloader(tmp_settings, FakeClient(payload), store, budget, probe=fake_probe())
    candidate = make_candidate(claimed_size=50)
    assert downloader.download(candidate).status == "downloaded"
    outcome = downloader.download(candidate)
    assert outcome.status == "skipped"
    assert outcome.reason == "already in library"
    assert budget.used_bytes == 50


def test_partial_file_is_resumed_with_range_request(tmp_settings):
    payload = b"0123456789abcdefghij" * 5
    partial = tmp_settings.partial_root / "wm-test1234.part"
    partial.parent.mkdir(parents=True, exist_ok=True)
    partial.write_bytes(payload[:10])

    client = FakeClient(payload)
    store = StateStore(tmp_settings.data_root)
    budget = LibraryBudget(1000, used_bytes=10)
    downloader = Downloader(tmp_settings, client, store, budget, probe=fake_probe())

    outcome = downloader.download(make_candidate(claimed_size=len(payload)))
    assert outcome.status == "downloaded"
    assert outcome.bytes_downloaded == len(payload) - 10
    assert any(headers.get("Range") == "bytes=10-" for _, headers, method in client.requests if method == "GET")
    assert not partial.exists()
    assert budget.used_bytes == len(payload)


def test_budget_exhaustion_skips_without_request(tmp_settings):
    client = FakeClient(b"z" * 100)
    store = StateStore(tmp_settings.data_root)
    budget = LibraryBudget(50)
    downloader = Downloader(tmp_settings, client, store, budget, probe=fake_probe())
    outcome = downloader.download(make_candidate(claimed_size=100))
    assert outcome.status == "skipped"
    assert outcome.reason == "library budget exhausted"
    assert client.requests == []
    assert budget.used_bytes == 0


def test_invalid_metadata_removes_partial_and_releases_budget(tmp_settings):
    payload = b"q" * 100
    store = StateStore(tmp_settings.data_root)
    budget = LibraryBudget(1000)
    downloader = Downloader(
        tmp_settings,
        FakeClient(payload),
        store,
        budget,
        probe=fake_probe("Video"),  # landscape metadata for a Short request is invalid
    )
    outcome = downloader.download(make_candidate(content_type="Short", claimed_size=100))
    assert outcome.status == "skipped"
    assert "vertical" in (outcome.reason or "")
    assert not (tmp_settings.partial_root / "wm-test1234.part").exists()
    assert budget.used_bytes == 0
    assert budget.reserved_bytes == 0
    assert store.load_library() == []


def test_http_failure_reports_failed_without_library_entry(tmp_settings):
    settings = replace(tmp_settings, download=replace(tmp_settings.download, max_retries=0))
    store = StateStore(settings.data_root)
    budget = LibraryBudget(1000)
    downloader = Downloader(settings, FailingClient(b""), store, budget, probe=fake_probe())
    outcome = downloader.download(make_candidate(claimed_size=100))
    assert outcome.status == "failed"
    assert budget.used_bytes == 0
    assert budget.reserved_bytes == 0
    assert store.load_library() == []
