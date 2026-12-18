import type { Quality } from "./types";

export function nativeQualities(manifest: string, masterUrl: string): Quality[] {
  const variants = new Map<number, Quality>();
  let height: number | undefined;

  for (const rawLine of manifest.split(/\r?\n/)) {
    const line = rawLine.trim();
    if (line.startsWith("#EXT-X-STREAM-INF:")) {
      const match = line.match(/(?:[:,])RESOLUTION=\d+x(\d+)(?:,|$)/i);
      height = match ? Number(match[1]) : undefined;
      continue;
    }

    if (!line || line.startsWith("#") || !height) continue;
    try {
      const url = new URL(line, masterUrl);
      if (url.protocol === "https:" || url.protocol === "http:") {
        variants.set(height, { height, url: url.href });
      }
    } catch {
      // A malformed rendition does not prevent native playback of the master.
    }
    height = undefined;
  }

  return [...variants.values()].sort((a, b) => a.height - b.height);
}

export function formatTime(seconds: number) {
  const total = Number.isFinite(seconds) ? Math.max(0, Math.floor(seconds)) : 0;
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const remainder = String(total % 60).padStart(2, "0");

  return hours ? `${hours}:${String(minutes).padStart(2, "0")}:${remainder}` : `${minutes}:${remainder}`;
}
