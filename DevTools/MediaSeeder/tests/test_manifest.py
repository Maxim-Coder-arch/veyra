from __future__ import annotations

import json

import jsonschema

from media_seeder.downloader.storage import read_json
from media_seeder.manifest import build_manifests
from media_seeder.models import LibraryItem, ProbeMetadata, VideoCandidate


def make_item(tmp_settings, index: int, content_type: str) -> LibraryItem:
    candidate_id = f"wm-test{index:04d}"
    directory = "shorts" if content_type == "Short" else "videos"
    relative = f"data/media/{directory}/{candidate_id}.webm"
    path = tmp_settings.root / relative
    payload = bytes([index % 256]) * (100 + index)
    path.write_bytes(payload)

    if content_type == "Short":
        metadata = ProbeMetadata(
            duration_seconds=45.0 + index, width=1080, height=1920, orientation="portrait",
            format="webm", video_codec="vp9", audio_codec=None, has_audio=False,
            fps=30.0, size_bytes=len(payload),
        )
        category = "Животные"
    else:
        metadata = ProbeMetadata(
            duration_seconds=120.0 + index, width=1920, height=1080, orientation="landscape",
            format="webm", video_codec="vp9", audio_codec="opus", has_audio=True,
            fps=30.0, size_bytes=len(payload),
        )
        category = "Путешествия" if index % 2 else "Наука"

    candidate = VideoCandidate(
        id=candidate_id,
        source="Wikimedia Commons",
        source_id=f"commons:{index}",
        page_url=f"https://commons.wikimedia.org/wiki/File:Test_{index}.webm",
        download_url=f"https://example.invalid/{index}.webm",
        title=f"Test video {index}",
        description=f"Описание {index}",
        topic="test",
        category=category,
        content_type=content_type,
        source_author="Author",
        license="CC BY 4.0",
        license_url="https://creativecommons.org/licenses/by/4.0",
        attribution=f"«Test video {index}» — Author, CC BY 4.0.",
    )
    return LibraryItem(
        candidate=candidate,
        file=relative,
        sha256="0" * 64,
        metadata=metadata,
        validated_at="2026-01-01T00:00:00Z",
    )


def test_build_manifests_writes_consistent_files(tmp_settings):
    library = [make_item(tmp_settings, index, "Video") for index in range(4)]
    library += [make_item(tmp_settings, index, "Short") for index in range(10, 12)]

    result = build_manifests(tmp_settings, library)
    assert result.creators == 22
    assert result.videos == 4
    assert result.shorts == 2
    assert result.total_bytes == sum(item.metadata.size_bytes for item in library)
    # The fixture is smaller than the configured targets, so only target warnings are expected.
    assert all(item["id"].startswith("target:") for item in result.skipped)

    manifests = tmp_settings.manifests_root
    creators = read_json(manifests / "creators.json")
    videos = read_json(manifests / "videos.json")
    batch = read_json(manifests / "seed-batch.json")

    assert batch["counts"] == {"creators": 22, "regularVideos": 4, "shorts": 2, "totalVideos": 6}
    assert batch["totalSizeBytes"] == result.total_bytes
    assert batch["files"] == {
        "creators": "data/manifests/creators.json",
        "videos": "data/manifests/videos.json",
    }
    assert sum(batch["categories"].values()) == 6

    creator_ids = {creator["id"] for creator in creators["creators"]}
    assert len(creator_ids) == 22
    assert all(creator["avatarUrl"] is None and creator["bannerUrl"] is None for creator in creators["creators"])
    assert all(video["authorId"] in creator_ids for video in videos["videos"])
    assert len({video["authorId"] for video in videos["videos"]}) == 6
    for video in videos["videos"]:
        assert (tmp_settings.root / video["file"]).is_file()
        assert video["file"].startswith("data/media/")
        assert video["source"]["attribution"]

    for payload, schema_name in (
        (creators, "creators.schema.json"),
        (videos, "videos.schema.json"),
        (batch, "seed-batch.schema.json"),
    ):
        schema = json.loads((tmp_settings.root / "schemas" / schema_name).read_text(encoding="utf-8"))
        jsonschema.Draft202012Validator(schema).validate(payload)


def test_manifest_generation_is_deterministic(tmp_settings):
    library = [make_item(tmp_settings, index, "Video") for index in range(4)]
    library += [make_item(tmp_settings, index, "Short") for index in range(10, 12)]

    first = build_manifests(tmp_settings, library)
    first_videos = read_json(tmp_settings.manifests_root / "videos.json")["videos"]
    second = build_manifests(tmp_settings, library)
    second_videos = read_json(tmp_settings.manifests_root / "videos.json")["videos"]

    assert first.total_bytes == second.total_bytes
    assert [(v["id"], v["authorId"], v["file"]) for v in first_videos] == [
        (v["id"], v["authorId"], v["file"]) for v in second_videos
    ]


def test_missing_file_is_reported_and_not_included(tmp_settings):
    library = [make_item(tmp_settings, index, "Video") for index in range(3)]
    (tmp_settings.root / library[0].file).unlink()

    result = build_manifests(tmp_settings, library)
    assert result.videos == 2
    assert any(item["id"] == library[0].candidate.id for item in result.skipped)
