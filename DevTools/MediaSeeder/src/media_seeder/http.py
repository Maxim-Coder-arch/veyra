"""Small HTTP helper built on the standard library.

Used for metadata API calls and file downloads with retries and polite headers.
"""

from __future__ import annotations

import json
import time
import urllib.error
import urllib.parse
import urllib.request
from typing import Any


class HttpError(RuntimeError):
    def __init__(self, message: str, status: int | None = None) -> None:
        super().__init__(message)
        self.status = status


class HttpClient:
    def __init__(self, user_agent: str, timeout: float = 60.0, max_retries: int = 3, backoff: float = 2.0) -> None:
        self.user_agent = user_agent
        self.timeout = timeout
        self.max_retries = max_retries
        self.backoff = backoff

    def open(self, url: str, headers: dict[str, str] | None = None, method: str = "GET") -> Any:
        """Open a URL, retrying on transient errors. Caller must close the response."""

        merged = {"User-Agent": self.user_agent, "Accept": "*/*"}
        if headers:
            merged.update(headers)
        last_error: Exception | None = None
        for attempt in range(self.max_retries + 1):
            request = urllib.request.Request(url, headers=merged, method=method)
            try:
                return urllib.request.urlopen(request, timeout=self.timeout)
            except urllib.error.HTTPError as error:
                last_error = HttpError(f"HTTP {error.code} for {url}", status=error.code)
                if error.code in (429, 500, 502, 503, 504) and attempt < self.max_retries:
                    retry_after = error.headers.get("Retry-After")
                    delay = self.backoff * (attempt + 1)
                    if retry_after and retry_after.isdigit():
                        delay = max(delay, min(float(retry_after), 30.0))
                    time.sleep(delay)
                    continue
                raise last_error from error
            except (urllib.error.URLError, TimeoutError, ConnectionError) as error:
                last_error = HttpError(f"Network error for {url}: {error}")
                if attempt < self.max_retries:
                    time.sleep(self.backoff * (attempt + 1))
                    continue
                raise last_error from error
        raise last_error or HttpError(f"Failed to fetch {url}")

    def get_json(self, url: str, params: dict[str, Any] | None = None) -> dict[str, Any]:
        if params:
            query = urllib.parse.urlencode(params)
            separator = "&" if "?" in url else "?"
            url = f"{url}{separator}{query}"
        for attempt in range(self.max_retries + 1):
            response = self.open(url)
            try:
                payload = response.read().decode("utf-8")
            finally:
                response.close()
            try:
                return json.loads(payload)
            except json.JSONDecodeError:
                if attempt < self.max_retries:
                    time.sleep(self.backoff * (attempt + 1))
                    continue
                raise HttpError(f"Invalid JSON from {url}")
        raise HttpError(f"Invalid JSON from {url}")
