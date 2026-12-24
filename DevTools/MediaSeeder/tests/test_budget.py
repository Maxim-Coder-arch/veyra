from __future__ import annotations

import pytest

from media_seeder.downloader.budget import LibraryBudget


def test_reserve_and_release_accounting():
    budget = LibraryBudget(1000, used_bytes=200)
    assert budget.remaining_bytes == 800
    assert budget.try_reserve(500)
    assert budget.remaining_bytes == 300
    assert not budget.try_reserve(301)
    budget.adjust_used(450)
    budget.release(500)
    assert budget.used_bytes == 650
    assert budget.remaining_bytes == 350


def test_used_bytes_cannot_go_negative():
    budget = LibraryBudget(100, used_bytes=10)
    budget.adjust_used(-50)
    assert budget.used_bytes == 0


def test_snapshot_reports_gib():
    budget = LibraryBudget(8 * 1024 ** 3, used_bytes=1024 ** 3)
    snapshot = budget.snapshot()
    assert snapshot["usedGiB"] == 1.0
    assert snapshot["remainingGiB"] == 7.0


def test_invalid_values_rejected():
    with pytest.raises(ValueError):
        LibraryBudget(0)
    with pytest.raises(ValueError):
        LibraryBudget(10, used_bytes=-1)
    budget = LibraryBudget(10)
    with pytest.raises(ValueError):
        budget.try_reserve(-1)
