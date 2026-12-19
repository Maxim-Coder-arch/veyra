"""Thread-safe accounting for the local library size limit (bytes)."""

from __future__ import annotations

import threading

GIB = 1024 ** 3


class BudgetExceeded(RuntimeError):
    pass


class LibraryBudget:
    """Tracks used and reserved bytes against a hard limit."""

    def __init__(self, max_bytes: int, used_bytes: int = 0) -> None:
        if max_bytes <= 0:
            raise ValueError("max_bytes must be positive")
        if used_bytes < 0:
            raise ValueError("used_bytes must not be negative")
        self.max_bytes = max_bytes
        self._used = used_bytes
        self._reserved = 0
        self._lock = threading.Lock()

    @property
    def used_bytes(self) -> int:
        with self._lock:
            return self._used

    @property
    def reserved_bytes(self) -> int:
        with self._lock:
            return self._reserved

    @property
    def remaining_bytes(self) -> int:
        with self._lock:
            return max(0, self.max_bytes - self._used - self._reserved)

    def try_reserve(self, amount: int) -> bool:
        if amount < 0:
            raise ValueError("reservation must not be negative")
        with self._lock:
            if self._used + self._reserved + amount > self.max_bytes:
                return False
            self._reserved += amount
            return True

    def release(self, reserved: int, actual_bytes: int = 0) -> None:
        with self._lock:
            self._reserved = max(0, self._reserved - reserved)
            self._used = max(0, self._used + actual_bytes)

    def adjust_used(self, delta: int) -> None:
        """Adjust accounted bytes, e.g. when a tracked partial file is moved or removed."""

        with self._lock:
            self._used = max(0, self._used + delta)

    def snapshot(self) -> dict[str, float | int]:
        with self._lock:
            used = self._used
            remaining = max(0, self.max_bytes - self._used - self._reserved)
            return {
                "maxBytes": self.max_bytes,
                "usedBytes": used,
                "reservedBytes": self._reserved,
                "remainingBytes": remaining,
                "usedGiB": round(used / GIB, 3),
                "remainingGiB": round(remaining / GIB, 3),
            }
