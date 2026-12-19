"""Shared data structures for candidates, library items and manifests."""

from __future__ import annotations

from dataclasses import asdict, dataclass, field
from typing import Any, Literal

ContentType = Literal["Video", "Short"]


@dataclass
class VideoCandidate:
    """A video discovered in a source before it is downloaded."""

    id: str
    source: str
    source_id: str
    page_url: str
    download_url: str
    title: str
    description: str
    topic: str
    category: str
    content_type: ContentType
    source_author: str
    license: str
    license_url: str
    attribution: str
    claimed_duration_seconds: float | None = None
    claimed_width: int | None = None
    claimed_height: int | None = None
    claimed_size_bytes: int | None = None
    mime_type: str = "video/webm"

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)

    @classmethod
    def from_dict(cls, data: dict[str, Any]) -> "VideoCandidate":
        return cls(**{key: data.get(key) for key in cls.__dataclass_fields__})


@dataclass
class ProbeMetadata:
    """Facts reported by ffprobe for a downloaded file."""

    duration_seconds: float
    width: int
    height: int
    orientation: str
    format: str
    video_codec: str
    audio_codec: str | None
    has_audio: bool
    fps: float | None
    size_bytes: int

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)

    @classmethod
    def from_dict(cls, data: dict[str, Any]) -> "ProbeMetadata":
        return cls(**data)


@dataclass
class LibraryItem:
    """A validated video stored in the local library."""

    candidate: VideoCandidate
    file: str  # relative to the MediaSeeder root, forward slashes
    sha256: str
    metadata: ProbeMetadata
    validated_at: str

    def to_dict(self) -> dict[str, Any]:
        return {
            "candidate": self.candidate.to_dict(),
            "file": self.file,
            "sha256": self.sha256,
            "metadata": self.metadata.to_dict(),
            "validated_at": self.validated_at,
        }

    @classmethod
    def from_dict(cls, data: dict[str, Any]) -> "LibraryItem":
        return cls(
            candidate=VideoCandidate.from_dict(data["candidate"]),
            file=data["file"],
            sha256=data["sha256"],
            metadata=ProbeMetadata.from_dict(data["metadata"]),
            validated_at=data["validated_at"],
        )


@dataclass
class ManifestCreator:
    id: str
    username: str
    display_name: str
    slug: str
    description: str
    email: str
    avatar_url: str | None = None
    banner_url: str | None = None

    def to_dict(self) -> dict[str, Any]:
        return {
            "id": self.id,
            "username": self.username,
            "displayName": self.display_name,
            "slug": self.slug,
            "description": self.description,
            "email": self.email,
            "avatarUrl": self.avatar_url,
            "bannerUrl": self.banner_url,
        }


@dataclass
class ManifestSource:
    name: str
    page_url: str
    download_url: str
    author: str
    license: str
    license_url: str
    attribution: str

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)


@dataclass
class ManifestVideo:
    id: str
    content_type: ContentType
    title: str
    description: str
    category: str
    author_id: str
    file: str
    file_size_bytes: int
    metadata: ProbeMetadata
    source: ManifestSource

    def to_dict(self) -> dict[str, Any]:
        return {
            "id": self.id,
            "contentType": self.content_type,
            "title": self.title,
            "description": self.description,
            "category": self.category,
            "authorId": self.author_id,
            "file": self.file,
            "fileSizeBytes": self.file_size_bytes,
            "metadata": {
                "durationSeconds": round(self.metadata.duration_seconds, 3),
                "width": self.metadata.width,
                "height": self.metadata.height,
                "orientation": self.metadata.orientation,
                "format": self.metadata.format,
                "videoCodec": self.metadata.video_codec,
                "audioCodec": self.metadata.audio_codec,
                "hasAudio": self.metadata.has_audio,
                "fps": round(self.metadata.fps, 3) if self.metadata.fps is not None else None,
                "sizeBytes": self.metadata.size_bytes,
            },
            "source": self.source.to_dict(),
        }


@dataclass
class Report:
    """Summary written to data/reports/last-run.json."""

    command: str
    generated_at: str
    summary: dict[str, Any] = field(default_factory=dict)
    skipped: list[dict[str, str]] = field(default_factory=list)

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)
