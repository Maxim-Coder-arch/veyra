"""Content rules applied to actual ffprobe metadata."""

from __future__ import annotations

from media_seeder.config import Settings
from media_seeder.models import ProbeMetadata

ALLOWED_FORMATS = {"webm", "mp4", "mov", "mkv"}


def validate_metadata(metadata: ProbeMetadata, content_type: str, settings: Settings) -> list[str]:
    issues: list[str] = []
    if metadata.format not in ALLOWED_FORMATS:
        issues.append(f"unsupported container format '{metadata.format}'")
    if metadata.size_bytes <= 0:
        issues.append("file is empty")
    elif metadata.size_bytes > settings.max_file_bytes[content_type]:
        issues.append(
            f"file size {metadata.size_bytes} bytes exceeds limit {settings.max_file_bytes[content_type]} bytes"
        )
    if min(metadata.width, metadata.height) < settings.resolutions.min_short_side:
        issues.append(
            f"resolution {metadata.width}x{metadata.height} is below minimum short side {settings.resolutions.min_short_side}"
        )

    if content_type == "Short":
        if metadata.duration_seconds > settings.durations.short_max_seconds:
            issues.append(
                f"duration {metadata.duration_seconds:.1f}s exceeds Shorts limit {settings.durations.short_max_seconds:.0f}s"
            )
        if metadata.height <= metadata.width:
            issues.append(f"Shorts must be vertical, got {metadata.width}x{metadata.height}")
        else:
            aspect = metadata.width / metadata.height
            if not (settings.resolutions.short_aspect_min <= aspect <= settings.resolutions.short_aspect_max):
                issues.append(
                    f"aspect ratio {aspect:.3f} is outside Shorts range "
                    f"{settings.resolutions.short_aspect_min}-{settings.resolutions.short_aspect_max}"
                )
    else:
        if not (settings.durations.video_min_seconds <= metadata.duration_seconds <= settings.durations.video_max_seconds):
            issues.append(
                f"duration {metadata.duration_seconds:.1f}s is outside regular range "
                f"{settings.durations.video_min_seconds:.0f}-{settings.durations.video_max_seconds:.0f}s"
            )
    return issues
