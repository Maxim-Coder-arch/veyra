from __future__ import annotations

from media_seeder.metadata.validation import validate_metadata
from media_seeder.models import ProbeMetadata


def metadata(**overrides):
    values = dict(
        duration_seconds=120.0,
        width=1920,
        height=1080,
        orientation="landscape",
        format="webm",
        video_codec="vp9",
        audio_codec="opus",
        has_audio=True,
        fps=30.0,
        size_bytes=10 * 1024 * 1024,
    )
    values.update(overrides)
    return ProbeMetadata(**values)


def test_regular_video_accepted(real_settings):
    assert validate_metadata(metadata(), "Video", real_settings) == []


def test_regular_video_duration_limits(real_settings):
    issues = validate_metadata(metadata(duration_seconds=30), "Video", real_settings)
    assert any("outside regular range" in issue for issue in issues)
    issues = validate_metadata(metadata(duration_seconds=400), "Video", real_settings)
    assert any("outside regular range" in issue for issue in issues)


def test_short_requires_vertical_aspect(real_settings):
    issues = validate_metadata(metadata(duration_seconds=60), "Short", real_settings)
    assert any("vertical" in issue for issue in issues)


def test_vertical_short_accepted(real_settings):
    vertical = metadata(duration_seconds=60, width=1080, height=1920, orientation="portrait")
    assert validate_metadata(vertical, "Short", real_settings) == []


def test_short_too_long_rejected(real_settings):
    vertical = metadata(duration_seconds=181, width=1080, height=1920, orientation="portrait")
    issues = validate_metadata(vertical, "Short", real_settings)
    assert any("exceeds Shorts limit" in issue for issue in issues)


def test_low_resolution_rejected(real_settings):
    small = metadata(width=640, height=360)
    issues = validate_metadata(small, "Video", real_settings)
    assert any("below minimum short side" in issue for issue in issues)


def test_file_size_limit_rejected(real_settings):
    large = metadata(size_bytes=real_settings.max_file_bytes["Video"] + 1)
    issues = validate_metadata(large, "Video", real_settings)
    assert any("exceeds limit" in issue for issue in issues)
