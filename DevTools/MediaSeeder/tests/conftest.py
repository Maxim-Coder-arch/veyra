from __future__ import annotations

import shutil
from dataclasses import replace
from pathlib import Path

import pytest

from media_seeder.config import load_settings

REPO_ROOT = Path(__file__).resolve().parents[1]


@pytest.fixture
def real_settings():
    return load_settings(REPO_ROOT / "config", REPO_ROOT)


@pytest.fixture
def tmp_settings(tmp_path, real_settings):
    root = tmp_path / "root"
    for relative in (
        "data/media/videos",
        "data/media/shorts",
        "data/manifests",
        "data/cache",
        "data/reports",
    ):
        (root / relative).mkdir(parents=True)
    shutil.copytree(REPO_ROOT / "schemas", root / "schemas")
    return replace(
        real_settings,
        root=root,
        data_root=root / "data",
        media_root=root / "data" / "media",
        manifests_root=root / "data" / "manifests",
        reports_root=root / "data" / "reports",
        cache_root=root / "data" / "cache",
    )
