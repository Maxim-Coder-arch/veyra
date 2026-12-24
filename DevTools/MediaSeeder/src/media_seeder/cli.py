"""Command line interface for MediaSeeder."""

from __future__ import annotations

import argparse
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from typing import Callable

from media_seeder import MANIFEST_VERSION
from media_seeder.config import ConfigError, Settings, load_settings
from media_seeder.downloader.budget import LibraryBudget
from media_seeder.downloader.downloader import Downloader, DownloadOutcome, sha256_file
from media_seeder.downloader.storage import StateStore, utc_now
from media_seeder.http import HttpClient
from media_seeder.manifest import ManifestError, build_manifests
from media_seeder.metadata.ffprobe import ProbeError, probe_file
from media_seeder.metadata.validation import validate_metadata
from media_seeder.models import LibraryItem, Report
from media_seeder.sources import create_registry

GIB = 1024 ** 3


def find_root(explicit: str | None) -> Path:
    candidates: list[Path] = []
    if explicit:
        candidates.append(Path(explicit))
    candidates.extend([Path.cwd(), Path.cwd().parent, Path(__file__).resolve().parents[2]])
    for candidate in candidates:
        resolved = candidate.resolve()
        if (resolved / "config" / "settings.yaml").is_file():
            return resolved
    raise ConfigError("Could not locate MediaSeeder root (config/settings.yaml). Use --root <path>.")


def format_bytes(value: int) -> str:
    return f"{value} B ({value / GIB:.2f} GiB)"


def usage_bytes(settings: Settings) -> int:
    """Counts every file currently stored under data/media and data/cache/partial."""

    total = 0
    for root in (settings.media_root, settings.partial_root):
        if not root.exists():
            continue
        for path in root.rglob("*"):
            if path.is_file():
                total += path.stat().st_size
    return total


def reconcile_library(settings: Settings, library: list[LibraryItem]) -> tuple[list[LibraryItem], list[dict[str, str]]]:
    kept: list[LibraryItem] = []
    dropped: list[dict[str, str]] = []
    for item in library:
        if (settings.root / item.file).is_file():
            kept.append(item)
        else:
            dropped.append({"id": item.candidate.id, "reason": f"file missing: {item.file}"})
    return kept, dropped


def count_by_type(library: list[LibraryItem]) -> dict[str, int]:
    return {
        "Video": sum(1 for item in library if item.candidate.content_type == "Video"),
        "Short": sum(1 for item in library if item.candidate.content_type == "Short"),
    }


def safe_download(downloader: Downloader, candidate) -> DownloadOutcome:
    """Never let an unexpected error in one worker abort the whole batch."""

    try:
        return downloader.download(candidate)
    except Exception as error:  # noqa: BLE001 - keep batch running
        return DownloadOutcome("failed", candidate.id, f"unexpected error: {error}")


def interleave_by_category(candidates: list) -> list:
    """Round-robin across categories so a small batch stays diverse."""

    groups: dict[tuple[str, str], list] = {}
    order: list[tuple[str, str]] = []
    for candidate in candidates:
        key = (candidate.content_type, candidate.category)
        if key not in groups:
            groups[key] = []
            order.append(key)
        groups[key].append(candidate)

    result: list = []
    position = 0
    while True:
        added = False
        for key in order:
            bucket = groups[key]
            if position < len(bucket):
                result.append(bucket[position])
                added = True
        if not added:
            break
        position += 1
    return result


def command_search(settings: Settings, args: argparse.Namespace) -> int:
    store = StateStore(settings.data_root)
    registry = create_registry(settings)
    existing = {} if args.refresh else {candidate.id: candidate for candidate in store.load_candidates()}

    ordered: dict[str, object] = {}
    found_counts = {"Video": 0, "Short": 0}
    queries = []
    if args.type in ("all", "Video"):
        queries.extend((query, "Video") for query in settings.search.regular)
    if args.type in ("all", "Short"):
        queries.extend((query, "Short") for query in settings.search.short)

    per_query_errors: list[dict[str, str]] = []
    for query, content_type in queries:
        source = registry.get(query.source)
        limit = args.limit or query.limit
        try:
            candidates = source.search(query, content_type, limit)
        except Exception as error:  # noqa: BLE001 - keep searching other topics
            per_query_errors.append({"query": query.topic, "reason": str(error)})
            print(f"  ! {query.topic}: {error}", file=sys.stderr)
            continue
        new_for_query = 0
        for candidate in candidates:
            if candidate.id not in ordered:
                ordered[candidate.id] = candidate
                new_for_query += 1
                found_counts[content_type] += 1
        print(f"  {content_type:5} {query.topic:24} -> {len(candidates):3} matches ({new_for_query} new)")
        time.sleep(args.delay)

    for candidate_id, candidate in existing.items():
        if candidate_id not in ordered:
            ordered[candidate_id] = candidate

    candidates_list = list(ordered.values())
    store.save_candidates(candidates_list)
    report = Report(
        command="search",
        generated_at=utc_now(),
        summary={
            "queries": len(queries),
            "matches": found_counts,
            "totalCandidates": len(candidates_list),
            "cache": str(store.candidates_path.relative_to(settings.root).as_posix()),
        },
        skipped=per_query_errors,
    )
    store.save_report(report)
    print(f"Search complete: {found_counts['Video']} regular, {found_counts['Short']} shorts, {len(candidates_list)} cached candidates")
    return 0


def command_download(settings: Settings, args: argparse.Namespace) -> int:
    store = StateStore(settings.data_root)
    library, dropped = reconcile_library(settings, store.load_library())
    store.save_library(library)

    used = usage_bytes(settings)
    budget = LibraryBudget(settings.max_library_bytes, used)
    snapshot = budget.snapshot()
    print(
        f"Library budget: {format_bytes(int(snapshot['usedBytes']))} used, "
        f"{format_bytes(int(snapshot['remainingBytes']))} remaining of {format_bytes(settings.max_library_bytes)}"
    )

    candidates = store.load_candidates()
    if not candidates:
        print("No cached candidates. Run 'search' first.", file=sys.stderr)
        return 2

    client = HttpClient(
        settings.user_agent,
        timeout=settings.download.timeout_seconds,
        max_retries=settings.download.max_retries,
        backoff=settings.download.retry_backoff_seconds,
    )
    downloader = Downloader(settings, client, store, budget)

    counts = count_by_type(library)
    remaining = {
        "Video": max(0, settings.targets.regular - counts["Video"]),
        "Short": max(0, settings.targets.short - counts["Short"]),
    }
    if args.type != "all":
        remaining = {key: (value if key == args.type else 0) for key, value in remaining.items()}
    if args.limit:
        total_remaining = remaining["Video"] + remaining["Short"]
        if args.limit < total_remaining:
            # Scale targets down proportionally when a limit is requested.
            remaining["Video"] = min(remaining["Video"], args.limit)
            remaining["Short"] = min(remaining["Short"], max(0, args.limit - remaining["Video"]))

    in_library = {item.candidate.id for item in library}
    queue = interleave_by_category([
        candidate
        for candidate in candidates
        if candidate.id not in in_library
        and (args.type == "all" or candidate.content_type == args.type)
        and remaining.get(candidate.content_type, 0) > 0
    ])

    outcomes: list[DownloadOutcome] = []
    skipped: list[dict[str, str]] = [{"id": item["id"], "reason": item["reason"]} for item in dropped]
    index = 0
    while index < len(queue) and (remaining["Video"] > 0 or remaining["Short"] > 0):
        if budget.remaining_bytes <= 0:
            print("Library budget exhausted; stopping downloads.", file=sys.stderr)
            break
        chunk: list = []
        while index < len(queue) and len(chunk) < settings.download.concurrency:
            candidate = queue[index]
            if remaining.get(candidate.content_type, 0) <= 0:
                index += 1
                continue
            # Avoid reserving a slot for a type that has no remaining target.
            chunk.append(candidate)
            index += 1
        if not chunk:
            break
        # Do not exceed the per-type target within one concurrent batch.
        allowed: list = []
        type_slots = dict(remaining)
        for candidate in chunk:
            if type_slots.get(candidate.content_type, 0) > 0:
                allowed.append(candidate)
                type_slots[candidate.content_type] -= 1
        if not allowed:
            continue

        if len(allowed) == 1:
            results = [safe_download(downloader, allowed[0])]
        else:
            with ThreadPoolExecutor(max_workers=len(allowed)) as executor:
                results = list(executor.map(lambda candidate: safe_download(downloader, candidate), allowed))

        for outcome in results:
            outcomes.append(outcome)
            label = outcome.status
            if outcome.item is not None:
                candidate = outcome.item.candidate
                remaining[candidate.content_type] -= 1
                print(
                    f"  + {candidate.content_type:5} {candidate.id} "
                    f"({outcome.item.metadata.duration_seconds:.0f}s, "
                    f"{outcome.item.metadata.width}x{outcome.item.metadata.height}, "
                    f"{format_bytes(outcome.item.metadata.size_bytes)})"
                )
            else:
                print(f"  - {label:8} {outcome.candidate_id}: {outcome.reason}")
                if outcome.status != "downloaded":
                    skipped.append({"id": outcome.candidate_id, "reason": f"{label}: {outcome.reason}"})

        print(f"  budget: {format_bytes(budget.used_bytes)} used, {format_bytes(budget.remaining_bytes)} remaining")

    library = store.load_library()
    final_counts = count_by_type(library)
    snapshot = budget.snapshot()
    report = Report(
        command="download",
        generated_at=utc_now(),
        summary={
            "budget": snapshot,
            "downloaded": sum(1 for outcome in outcomes if outcome.status == "downloaded"),
            "skipped": sum(1 for outcome in outcomes if outcome.status == "skipped"),
            "failed": sum(1 for outcome in outcomes if outcome.status == "failed"),
            "library": final_counts,
            "targets": {"Video": settings.targets.regular, "Short": settings.targets.short},
        },
        skipped=skipped,
    )
    store.save_report(report)
    print(
        f"Download complete: {final_counts['Video']}/{settings.targets.regular} regular, "
        f"{final_counts['Short']}/{settings.targets.short} shorts; "
        f"{format_bytes(int(snapshot['usedBytes']))} used, {format_bytes(int(snapshot['remainingBytes']))} remaining"
    )
    return 0


def command_validate(settings: Settings, args: argparse.Namespace) -> int:
    store = StateStore(settings.data_root)
    library = store.load_library()
    kept: list[LibraryItem] = []
    skipped: list[dict[str, str]] = []
    for item in library:
        path = settings.root / item.file
        if not path.is_file():
            skipped.append({"id": item.candidate.id, "reason": f"file missing: {item.file}"})
            continue
        try:
            metadata = probe_file(path, settings.ffprobe_path)
        except ProbeError as error:
            skipped.append({"id": item.candidate.id, "reason": str(error)})
            continue
        issues = validate_metadata(metadata, item.candidate.content_type, settings)
        if issues:
            skipped.append({"id": item.candidate.id, "reason": "; ".join(issues)})
            continue
        checksum = sha256_file(path)
        if checksum != item.sha256:
            skipped.append({"id": item.candidate.id, "reason": "sha256 changed since download"})
            continue
        item.metadata = metadata
        item.validated_at = utc_now()
        kept.append(item)

    store.save_library(kept)
    counts = count_by_type(kept)
    report = Report(
        command="validate",
        generated_at=utc_now(),
        summary={
            "validated": len(kept),
            "invalid": len(skipped),
            "library": counts,
            "usedBytes": usage_bytes(settings),
        },
        skipped=skipped,
    )
    store.save_report(report)
    print(f"Validation complete: {len(kept)} valid ({counts['Video']} regular, {counts['Short']} shorts), {len(skipped)} invalid")
    return 0 if not skipped else 1


def command_manifest(settings: Settings, args: argparse.Namespace) -> int:
    store = StateStore(settings.data_root)
    library, dropped = reconcile_library(settings, store.load_library())
    try:
        result = build_manifests(settings, library)
    except ManifestError as error:
        print(f"Manifest error: {error}", file=sys.stderr)
        return 2
    report = Report(
        command="manifest",
        generated_at=utc_now(),
        summary={
            "manifestVersion": settings.manifest_version or MANIFEST_VERSION,
            "batchId": settings.batch_id,
            "creators": result.creators,
            "regularVideos": result.videos,
            "shorts": result.shorts,
            "totalVideos": result.videos + result.shorts,
            "totalSizeBytes": result.total_bytes,
            "categories": result.categories,
            "files": result.files,
        },
        skipped=[{"id": item["id"], "reason": item["reason"]} for item in dropped] + result.skipped,
    )
    store.save_report(report)
    print(
        f"Manifests written: {result.creators} creators, {result.videos} regular videos, "
        f"{result.shorts} shorts, {format_bytes(result.total_bytes)} total"
    )
    for category, count in result.categories.items():
        print(f"  {category:22} {count}")
    if result.skipped:
        print(f"  warnings: {len(result.skipped)}")
    return 0


def command_run(settings: Settings, args: argparse.Namespace) -> int:
    search_args = argparse.Namespace(type=args.type, limit=args.limit, refresh=args.refresh, delay=args.delay)
    if args.refresh or not StateStore(settings.data_root).candidates_path.exists():
        code = command_search(settings, search_args)
        if code != 0:
            return code
    download_args = argparse.Namespace(type=args.type, limit=args.limit)
    code = command_download(settings, download_args)
    if code not in (0, 2):
        return code
    command_validate(settings, argparse.Namespace())
    return command_manifest(settings, argparse.Namespace())


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(prog="media-seeder", description="Prepare the Veyra development media library")
    parser.add_argument("--root", help="MediaSeeder root directory (defaults to auto-detection)")
    subparsers = parser.add_subparsers(dest="command", required=True)

    def add_common(sub: argparse.ArgumentParser) -> None:
        sub.add_argument("--type", choices=("all", "Video", "Short"), default="all", help="Content type filter")

    search = subparsers.add_parser("search", help="Search sources for candidate videos")
    add_common(search)
    search.add_argument("--limit", type=int, help="Override per-query result limit")
    search.add_argument("--refresh", action="store_true", help="Ignore cached candidates")
    search.add_argument("--delay", type=float, default=0.5, help="Delay between source queries (seconds)")

    download = subparsers.add_parser("download", help="Download, probe and validate candidates within the library budget")
    add_common(download)
    download.add_argument("--limit", type=int, help="Stop after this many successful downloads")

    subparsers.add_parser("validate", help="Re-validate files in the local library")

    subparsers.add_parser("manifest", help="Build JSON manifests from the validated library")

    run = subparsers.add_parser("run", help="Run search, download, validate and manifest")
    add_common(run)
    run.add_argument("--limit", type=int, help="Stop after this many successful downloads")
    run.add_argument("--refresh", action="store_true", help="Ignore cached candidates")
    run.add_argument("--delay", type=float, default=0.5, help="Delay between source queries (seconds)")
    return parser


def main(argv: list[str] | None = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        root = find_root(args.root)
        settings = load_settings(root / "config", root)
    except ConfigError as error:
        print(f"Configuration error: {error}", file=sys.stderr)
        return 2

    handlers: dict[str, Callable[[Settings, argparse.Namespace], int]] = {
        "search": command_search,
        "download": command_download,
        "validate": command_validate,
        "manifest": command_manifest,
        "run": command_run,
    }
    try:
        return handlers[args.command](settings, args)
    except KeyboardInterrupt:
        print("Interrupted.", file=sys.stderr)
        return 130


if __name__ == "__main__":
    raise SystemExit(main())
