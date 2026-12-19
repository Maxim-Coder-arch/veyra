from __future__ import annotations

from media_seeder.sources.wikimedia import is_allowed_license, pick_download_url


def video_info(width=1920, height=1080, size=50_000_000, url="https://upload.example/original.webm", derivatives=None):
    return {
        "url": url,
        "size": size,
        "width": width,
        "height": height,
        "derivatives": derivatives if derivatives is not None else [
            {"src": "https://upload.example/1080p.vp9.webm", "width": 1920, "height": 1080, "type": "video/webm"},
            {"src": "https://upload.example/720p.vp9.webm", "width": 1280, "height": 720, "type": "video/webm"},
            {"src": "https://upload.example/480p.vp9.webm", "width": 854, "height": 480, "type": "video/webm"},
        ],
    }


def test_1080p_original_is_used_when_it_fits():
    url, size, kind = pick_download_url(video_info(), 268_435_456)
    assert url.endswith("original.webm")
    assert size == 50_000_000
    assert kind == "original"


def test_4k_original_is_replaced_by_1080p_transcode():
    info = video_info(width=3840, height=2160, size=200_000_000)
    url, size, kind = pick_download_url(info, 268_435_456)
    assert url.endswith("1080p.vp9.webm")
    assert size is None
    assert kind == "video/webm"


def test_oversized_original_falls_back_to_transcode():
    info = video_info(width=1920, height=1080, size=400_000_000)
    url, _, _ = pick_download_url(info, 268_435_456)
    assert url.endswith("1080p.vp9.webm")


def test_original_kept_when_no_transcodes_exist():
    info = video_info(width=3840, height=2160, size=200_000_000, derivatives=[])
    url, size, kind = pick_download_url(info, 268_435_456)
    assert url.endswith("original.webm")
    assert size == 200_000_000
    assert kind == "original"


def test_license_filter_rejects_non_free_content():
    assert is_allowed_license("CC BY-SA 4.0")
    assert is_allowed_license("Public domain")
    assert is_allowed_license("CC0")
    assert not is_allowed_license("All rights reserved")
    assert not is_allowed_license("Fair use")
    assert not is_allowed_license("")
