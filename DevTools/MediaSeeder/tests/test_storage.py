from __future__ import annotations

from media_seeder.downloader.storage import StateStore, read_json, write_json


def test_write_and_read_json_roundtrip(tmp_path):
    path = tmp_path / "nested" / "payload.json"
    write_json(path, {"value": "привет", "number": 1})
    assert read_json(path) == {"value": "привет", "number": 1}
    assert not path.with_suffix(".json.tmp").exists()


def test_read_json_missing_returns_default(tmp_path):
    assert read_json(tmp_path / "missing.json", {"items": []}) == {"items": []}


def test_state_store_roundtrip_library(tmp_settings):
    store = StateStore(tmp_settings.data_root)
    assert store.load_library() == []
    store.save_library([])
    assert store.load_library() == []
    assert store.library_path.exists()
