"""JSON persistence for candidates cache, library index and reports.

Everything under data/ (except .gitkeep) is local and ignored by Git.
"""

from __future__ import annotations

import json
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from media_seeder.models import LibraryItem, Report, VideoCandidate


def utc_now() -> str:
    return datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z")


def write_json(path: Path, payload: Any) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


def read_json(path: Path, default: Any = None) -> Any:
    if not path.exists():
        return default
    return json.loads(path.read_text(encoding="utf-8"))


class StateStore:
    def __init__(self, data_root: Path) -> None:
        self.data_root = data_root
        self.candidates_path = data_root / "cache" / "candidates.json"
        self.library_path = data_root / "cache" / "library.json"
        self.report_path = data_root / "reports" / "last-run.json"

    def load_candidates(self) -> list[VideoCandidate]:
        payload = read_json(self.candidates_path, {"candidates": []})
        return [VideoCandidate.from_dict(item) for item in payload.get("candidates", [])]

    def save_candidates(self, candidates: list[VideoCandidate]) -> None:
        write_json(self.candidates_path, {
            "updatedAt": utc_now(),
            "candidates": [candidate.to_dict() for candidate in candidates],
        })

    def load_library(self) -> list[LibraryItem]:
        payload = read_json(self.library_path, {"items": []})
        return [LibraryItem.from_dict(item) for item in payload.get("items", [])]

    def save_library(self, items: list[LibraryItem]) -> None:
        write_json(self.library_path, {
            "updatedAt": utc_now(),
            "items": [item.to_dict() for item in items],
        })

    def save_report(self, report: Report) -> None:
        write_json(self.report_path, report.to_dict())
