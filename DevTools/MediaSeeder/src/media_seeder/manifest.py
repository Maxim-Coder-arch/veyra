"""Builds JSON manifests for BackendSeeder from the validated local library."""

from __future__ import annotations

from dataclasses import dataclass, field
from pathlib import Path
from typing import Any

from media_seeder.config import Settings
from media_seeder.downloader.storage import utc_now, write_json
from media_seeder.models import LibraryItem, ManifestCreator, ManifestSource, ManifestVideo

MAX_DESCRIPTION_LENGTH = 5000


class ManifestError(RuntimeError):
    """Raised when manifests cannot be produced."""


@dataclass
class ManifestResult:
    creators: int
    videos: int
    shorts: int
    total_bytes: int
    categories: dict[str, int] = field(default_factory=dict)
    skipped: list[dict[str, str]] = field(default_factory=list)
    files: list[str] = field(default_factory=list)


def build_creators(settings: Settings) -> list[ManifestCreator]:
    creators: list[ManifestCreator] = []
    for entry in settings.creators_pool[: settings.authors.count]:
        creators.append(
            ManifestCreator(
                id=entry["id"],
                username=entry["username"],
                display_name=entry["displayName"],
                slug=entry["slug"],
                description=entry["description"],
                email=f"{entry['username']}@{settings.authors.email_domain}",
            )
        )
    return creators


def _description_with_attribution(item: LibraryItem) -> str:
    candidate = item.candidate
    description = candidate.description.strip()
    attribution = candidate.attribution.strip()
    if attribution and attribution not in description:
        description = f"{description}\n\n{attribution}" if description else attribution
    return description[:MAX_DESCRIPTION_LENGTH]


def _select_items(settings: Settings, library: list[LibraryItem]) -> tuple[list[LibraryItem], list[dict[str, str]]]:
    skipped: list[dict[str, str]] = []
    usable: list[LibraryItem] = []
    for item in library:
        path = settings.root / item.file
        if not path.is_file():
            skipped.append({"id": item.candidate.id, "reason": f"file missing: {item.file}"})
            continue
        usable.append(item)

    selected: list[LibraryItem] = []
    for content_type, target in (("Video", settings.targets.regular), ("Short", settings.targets.short)):
        items = [item for item in usable if item.candidate.content_type == content_type]
        items.sort(key=lambda item: (item.candidate.category, item.candidate.title.lower(), item.candidate.id))
        if len(items) < target:
            skipped.append({
                "id": f"target:{content_type}",
                "reason": f"only {len(items)} of {target} {content_type} items available",
            })
        selected.extend(items[:target])
    return selected, skipped


def build_manifests(settings: Settings, library: list[LibraryItem]) -> ManifestResult:
    creators = build_creators(settings)
    if not creators:
        raise ManifestError("No creators configured")

    selected, skipped = _select_items(settings, library)
    if not selected:
        raise ManifestError("Library is empty; run 'download' before building manifests")

    # Deterministic assignment so repeated manifest runs produce identical files.
    ordered = sorted(selected, key=lambda item: (item.candidate.content_type, item.candidate.category, item.candidate.id))
    videos: list[ManifestVideo] = []
    categories: dict[str, int] = {}
    for index, item in enumerate(ordered):
        candidate = item.candidate
        author = creators[index % len(creators)]
        source = ManifestSource(
            name=candidate.source,
            page_url=candidate.page_url,
            download_url=candidate.download_url,
            author=candidate.source_author,
            license=candidate.license,
            license_url=candidate.license_url,
            attribution=candidate.attribution,
        )
        videos.append(
            ManifestVideo(
                id=candidate.id,
                content_type=candidate.content_type,
                title=candidate.title,
                description=_description_with_attribution(item),
                category=candidate.category,
                author_id=author.id,
                file=item.file,
                file_size_bytes=item.metadata.size_bytes,
                metadata=item.metadata,
                source=source,
            )
        )
        categories[candidate.category] = categories.get(candidate.category, 0) + 1

    videos.sort(key=lambda video: video.id)
    generated_at = utc_now()
    batch_id = settings.batch_id
    version = settings.manifest_version

    creators_payload = {
        "manifestVersion": version,
        "batchId": batch_id,
        "generatedAt": generated_at,
        "creators": [creator.to_dict() for creator in creators],
    }
    videos_payload = {
        "manifestVersion": version,
        "batchId": batch_id,
        "generatedAt": generated_at,
        "videos": [video.to_dict() for video in videos],
    }
    regular_count = sum(1 for video in videos if video.content_type == "Video")
    short_count = sum(1 for video in videos if video.content_type == "Short")
    total_bytes = sum(video.file_size_bytes for video in videos)

    manifests_dir = settings.manifests_root
    creators_path = manifests_dir / "creators.json"
    videos_path = manifests_dir / "videos.json"
    batch_path = manifests_dir / "seed-batch.json"

    def relative(path: Path) -> str:
        return path.resolve().relative_to(settings.root).as_posix()

    batch_payload = {
        "manifestVersion": version,
        "batchId": batch_id,
        "generatedAt": generated_at,
        "counts": {
            "creators": len(creators),
            "regularVideos": regular_count,
            "shorts": short_count,
            "totalVideos": len(videos),
        },
        "totalSizeBytes": total_bytes,
        "categories": dict(sorted(categories.items())),
        "files": {
            "creators": relative(creators_path),
            "videos": relative(videos_path),
        },
    }

    validate_payload(settings, "creators.schema.json", creators_payload)
    validate_payload(settings, "videos.schema.json", videos_payload)
    validate_payload(settings, "seed-batch.schema.json", batch_payload)

    write_json(creators_path, creators_payload)
    write_json(videos_path, videos_payload)
    write_json(batch_path, batch_payload)

    return ManifestResult(
        creators=len(creators),
        videos=regular_count,
        shorts=short_count,
        total_bytes=total_bytes,
        categories=dict(sorted(categories.items())),
        skipped=skipped,
        files=[relative(creators_path), relative(videos_path), relative(batch_path)],
    )


def validate_payload(settings: Settings, schema_name: str, payload: dict[str, Any]) -> None:
    """Validate a manifest payload against its JSON Schema when jsonschema is installed."""

    try:
        import jsonschema
    except ImportError:  # pragma: no cover - dependency is declared in pyproject.toml
        return
    schema_path = settings.root / "schemas" / schema_name
    if not schema_path.exists():
        raise ManifestError(f"Schema not found: {schema_path}")
    import json

    schema = json.loads(schema_path.read_text(encoding="utf-8"))
    errors = sorted(jsonschema.Draft202012Validator(schema).iter_errors(payload), key=lambda error: list(error.path))
    if errors:
        details = "; ".join(f"{'/'.join(map(str, error.path)) or '<root>'}: {error.message}" for error in errors[:5])
        raise ManifestError(f"{schema_name} validation failed: {details}")
