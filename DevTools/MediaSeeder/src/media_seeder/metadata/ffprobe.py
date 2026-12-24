"""FFprobe-based metadata extraction. Source claims are never trusted."""

from __future__ import annotations

import json
import os
import subprocess
from pathlib import Path

from media_seeder.models import ProbeMetadata


class ProbeError(RuntimeError):
    """Raised when a file cannot be read or probed."""


def _parse_fraction(value: str | None) -> float | None:
    if not value or value in ("0/0", "N/A"):
        return None
    try:
        if "/" in value:
            numerator, denominator = value.split("/", 1)
            denominator_value = float(denominator)
            if denominator_value == 0:
                return None
            result = float(numerator) / denominator_value
        else:
            result = float(value)
        return result if result > 0 else None
    except ValueError:
        return None


def _container_format(format_name: str, path: Path) -> str:
    names = [part.strip().lower() for part in format_name.split(",") if part.strip()]
    extension = path.suffix.lower().lstrip(".")
    if "webm" in names:
        return "webm"
    if any(name in names for name in ("mp4", "mov", "m4a", "3gp", "3g2", "mj2")):
        if extension in ("mov", "qt"):
            return "mov"
        return "mp4"
    if "matroska" in names:
        return "mkv"
    if extension in ("webm", "mp4", "mov", "mkv"):
        return extension
    return names[0] if names else extension or "unknown"


def probe_file(path: Path, ffprobe_path: str = "ffprobe") -> ProbeMetadata:
    if not path.exists() or not path.is_file():
        raise ProbeError(f"File not found: {path}")
    size = os.path.getsize(path)
    if size <= 0:
        raise ProbeError(f"File is empty: {path}")

    command = [
        ffprobe_path,
        "-v", "error",
        "-print_format", "json",
        "-show_format",
        "-show_streams",
        str(path),
    ]
    try:
        completed = subprocess.run(
            command,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=120,
            check=False,
        )
    except FileNotFoundError as error:
        raise ProbeError(f"ffprobe not found: {ffprobe_path}") from error
    except subprocess.TimeoutExpired as error:
        raise ProbeError(f"ffprobe timed out for {path.name}") from error

    if completed.returncode != 0:
        message = (completed.stderr or "").strip().splitlines()
        detail = message[-1] if message else "unknown error"
        raise ProbeError(f"ffprobe failed for {path.name}: {detail}")

    try:
        payload = json.loads(completed.stdout)
    except json.JSONDecodeError as error:
        raise ProbeError(f"ffprobe returned invalid JSON for {path.name}") from error

    streams = payload.get("streams") or []
    video_stream = next((stream for stream in streams if stream.get("codec_type") == "video"), None)
    if video_stream is None:
        raise ProbeError(f"No video stream in {path.name}")
    audio_stream = next((stream for stream in streams if stream.get("codec_type") == "audio"), None)

    fmt = payload.get("format") or {}
    duration_value = fmt.get("duration") or video_stream.get("duration")
    try:
        duration = float(duration_value)
    except (TypeError, ValueError):
        raise ProbeError(f"Duration is not available for {path.name}") from None
    if duration <= 0:
        raise ProbeError(f"Invalid duration for {path.name}")

    width = int(video_stream.get("width") or 0)
    height = int(video_stream.get("height") or 0)
    if width <= 0 or height <= 0:
        raise ProbeError(f"Invalid video dimensions for {path.name}")

    # Respect display matrix rotation: a rotated 1920x1080 frame is effectively vertical.
    rotation = 0
    for side_data in video_stream.get("side_data_list") or []:
        if "rotation" in side_data:
            try:
                rotation = int(float(side_data["rotation"]))
            except (TypeError, ValueError):
                rotation = 0
    tags_rotate = (video_stream.get("tags") or {}).get("rotate")
    if not rotation and tags_rotate:
        try:
            rotation = int(tags_rotate)
        except (TypeError, ValueError):
            rotation = 0
    if abs(rotation) % 180 == 90:
        width, height = height, width

    fps = _parse_fraction(video_stream.get("avg_frame_rate")) or _parse_fraction(video_stream.get("r_frame_rate"))
    orientation = "portrait" if height > width else "landscape" if width > height else "square"
    return ProbeMetadata(
        duration_seconds=round(duration, 3),
        width=width,
        height=height,
        orientation=orientation,
        format=_container_format(str(fmt.get("format_name") or ""), path),
        video_codec=str(video_stream.get("codec_name") or "unknown"),
        audio_codec=str(audio_stream.get("codec_name")) if audio_stream else None,
        has_audio=audio_stream is not None,
        fps=round(fps, 3) if fps else None,
        size_bytes=size,
    )
